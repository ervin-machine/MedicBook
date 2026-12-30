using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Responses;
using MedicBook.Services.Auth;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MedicBook.Services.Notifications;
using Stripe;
using DbPayment = MediBook.Services.Database.Entities.Payment;

namespace MediBook.Services.Payments;

public interface IPaymentService
{
    Task<PaymentIntentResponse> CreatePaymentIntentAsync(int appointmentId, CancellationToken ct = default);
    Task HandleWebhookAsync(string json, string? signatureHeader, CancellationToken ct = default);

    /// <summary>Vraca novac za placen termin. Ne baca gresku ako povrat ne uspije: greska ostaje na placanju.</summary>
    Task RefundAppointmentAsync(int appointmentId, CancellationToken ct = default);
}

public class PaymentService : IPaymentService
{
    private readonly MediBookDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IStripeClient _stripe;
    private readonly StripeSettings _settings;
    private readonly ILogger<PaymentService> _logger;
    private readonly IAppointmentNotifier _notifier;

    public PaymentService(MediBookDbContext db, ICurrentUser currentUser, IStripeClient stripe,
                          StripeSettings settings, ILogger<PaymentService> logger, IAppointmentNotifier notifier)
    {
        _db = db;
        _currentUser = currentUser;
        _stripe = stripe;
        _settings = settings;
        _logger = logger;
        _notifier = notifier;
    }


    // PaymentIntent
    public async Task<PaymentIntentResponse> CreatePaymentIntentAsync(int appointmentId, CancellationToken ct = default)
    {
        var patientId = _currentUser.PatientId ?? throw new ForbiddenException("Samo pacijent može platiti termin.");

        var appointment = await _db.Appointments
            .Include(a => a.Payments)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct) ?? throw new NotFoundException($"Termin s Id {appointmentId} ne postoji.");
        
        if (appointment.PatientId != patientId)
        {
            throw new ForbiddenException("Možete platiti samo svoj termin.");
        }
        if (appointment.StatusId != (int)AppointmentStatusEnum.Pending &&
            appointment.StatusId != (int)AppointmentStatusEnum.Confirmed)
        {
            throw new UserException("Može se platiti samo termin koji je na čekanju ili potvrđen.");
        }
        if(appointment.IsPaid)
        {
            throw new UserException("Termin je već plaćen.");
        }

        var paymentService = new PaymentIntentService(_stripe);

        var pending = appointment.Payments
            .Where(p => p.Status == PaymentStatus.Pending && p.Amount == appointment.Price)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefault();
        
        if(pending is not null)
        {
            var existing = await paymentService.GetAsync(pending.StripePaymentIntentId, cancellationToken: ct);
            if (existing.Status is "requires_payment_method" or "requires_confirmation" or "requires_action")
            {
                return ToResponse(pending, existing.ClientSecret);
            }
        }

        // Iznos se UVIJEK uzima iz termina na serveru, nikad od klijenta.
        var intent = await paymentService.CreateAsync(new PaymentIntentCreateOptions
        {
            Amount = ToMinorUnits(appointment.Price),
            Currency = _settings.Currency,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
            Description = $"MediBook pregled #{appointment.Id}",
            Metadata = new Dictionary<string, string> { ["appointmentId"] = appointment.Id.ToString() }
        }, cancellationToken: ct);

        var payment = new DbPayment
        {
            AppointmentId = appointment.Id,
            Amount = appointment.Price,
            Currency = _settings.Currency,
            Status = PaymentStatus.Pending,
            StripePaymentIntentId = intent.Id,
            CreatedAt = DateTime.UtcNow
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        return ToResponse(payment, intent.ClientSecret);
    }

    private PaymentIntentResponse ToResponse(DbPayment payment, string clientSecret) => new()
    {
        PaymentId = payment.Id,
        AppointmentId = payment.AppointmentId,
        ClientSecret = clientSecret,
        PublishableKey = _settings.PublishableKey,
        Amount = payment.Amount,
        Currency = payment.Currency
    };

    /// <summary>70.00 KM -> 7000 (feninzi): Stripe iznose prima u najmanjoj jedinici valute.</summary>
    private static long ToMinorUnits(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    // Webhook
    public async Task HandleWebhookAsync(string json, string? signatureHeader, CancellationToken ct = default)
    {
        Event stripeEvent;
        try {
            stripeEvent = EventUtility.ConstructEvent(json, signatureHeader, _settings.WebhookSecret,
                                                     throwOnApiVersionMismatch: false);   
        }
        catch (StripeException ex)
        {
            _logger.LogWarning("Stripe webhook s neispravnim potpisom: {Message}", ex.Message);
            throw new UserException("Neispravan Stripe potpis.");
        }

        _logger.LogInformation("Stripe webhook {EventType} ({EventId})", stripeEvent.Type, stripeEvent.Id);

        switch (stripeEvent.Type)
        {
            case "payment_intent.succeeded":
                await MarkPaidAsync((PaymentIntent)stripeEvent.Data.Object, ct);
                break;

            case "payment_intent.payment_failed":
                var failed = (PaymentIntent)stripeEvent.Data.Object;
                await MarkFailedAsync(failed.Id, failed.LastPaymentError?.Message, ct);
                break;

            default:
                // Ostale dogadjaje (charge.*, refund.*...) samo potvrdjujemo da ih Stripe ne salje ponovo.
                break;
        }
    }

     private async Task MarkPaidAsync(PaymentIntent intent, CancellationToken ct)
    {
        var payment = await _db.Payments
            .Include(p => p.Appointment)
            .FirstOrDefaultAsync(p => p.StripePaymentIntentId == intent.Id, ct);

        if (payment is null)
        {
            _logger.LogWarning("Webhook za nepoznat PaymentIntent {IntentId}", intent.Id);
            return;
        }

        // Idempotentnost: Stripe isti dogadjaj moze poslati vise puta.
        if (payment.Status is PaymentStatus.Paid or PaymentStatus.Refunded)
        {
            return;
        }

        payment.Status = PaymentStatus.Paid;
        payment.PaidAt = DateTime.UtcNow;
        payment.FailureMessage = null;
        payment.Appointment.IsPaid = true;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Termin {AppointmentId} placen ({Amount} {Currency})",
                               payment.AppointmentId, payment.Amount, payment.Currency);

        // Rijedak slucaj: pacijent je platio nakon sto je termin vec otkazan -> odmah vrati novac.
        if (payment.Appointment.StatusId == (int)AppointmentStatusEnum.Cancelled)
        {
            await RefundAppointmentAsync(payment.AppointmentId, ct);
        }
    }

    private async Task MarkFailedAsync(string intentId, string? message, CancellationToken ct)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.StripePaymentIntentId == intentId, ct);
        if (payment is null || payment.Status != PaymentStatus.Pending)
        {
            return;
        }

        payment.Status = PaymentStatus.Failed;
        payment.FailureMessage = message ?? "Plaćanje nije uspjelo.";
        await _db.SaveChangesAsync(ct);
    }

    // Refund
        public async Task RefundAppointmentAsync(int appointmentId, CancellationToken ct = default)
    {
        var payment = await _db.Payments
            .Include(p => p.Appointment)
            .Where(p => p.AppointmentId == appointmentId && p.Status == PaymentStatus.Paid)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (payment is null)
        {
            return;
        }

        var refunded = false;
        try
        {
            var refund = await new RefundService(_stripe).CreateAsync(
                new RefundCreateOptions { PaymentIntent = payment.StripePaymentIntentId },
                new RequestOptions { IdempotencyKey = $"medibook-refund-payment-{payment.Id}" },
                ct);

            payment.Status = PaymentStatus.Refunded;
            payment.StripeRefundId = refund.Id;
            payment.RefundedAt = DateTime.UtcNow;
            payment.FailureMessage = null;
            payment.Appointment.IsPaid = false;
            refunded = true;

            _logger.LogInformation("Povrat {RefundId} za termin {AppointmentId}", refund.Id, appointmentId);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Povrat za termin {AppointmentId} nije uspio", appointmentId);
            payment.FailureMessage = $"Povrat novca nije uspio: {ex.StripeError?.Message ?? ex.Message}";
        }

        await _db.SaveChangesAsync(ct);

        if (refunded)
        {
            await _notifier.RefundProcessedAsync(appointmentId, payment.Amount, payment.Currency, ct);
        }
    }
}