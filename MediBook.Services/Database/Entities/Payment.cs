using MedicBook.Model.Enums;

namespace MediBook.Services.Database.Entities;

public class Payment : IEntity
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public decimal Amount { get; set; }

    /// <summary>ISO kod valute malim slovima, kako ga Stripe ocekuje ("bam", "eur").</summary>
    public string Currency { get; set; } = "bam";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Id PaymentIntent-a iz Stripea (pi_...). Po njemu webhook nalazi placanje.</summary>
    public string StripePaymentIntentId { get; set; } = string.Empty;

    /// <summary>Id povrata iz Stripea (re_...), kad se uradi refund.</summary>
    public string? StripeRefundId { get; set; }

    public string? FailureMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public DateTime? RefundedAt { get; set; }
}