using Mapster;
using MapsterMapper;
using MedicBook.Model.Constants;
using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Auth;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Doctors;
using MedicBook.Services.Interfaces;
using MedicBook.Services.Payments;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MedicBook.Services.Notifications;

namespace MediBook.Services.Appointments;

public interface IAppointmentService : IService<AppointmentResponse, AppointmentSearchObject>
{
    Task<AppointmentDetailsResponse> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<AppointmentDetailsResponse> CreateAsync(AppointmentInsertRequest request, CancellationToken ct = default);
    Task<AppointmentDetailsResponse> ConfirmAsync(int id, CancellationToken ct = default);
    Task<AppointmentDetailsResponse> RejectAsync(int id, string reason, CancellationToken ct = default);
    Task<AppointmentDetailsResponse> CompleteAsync(int id, CancellationToken ct = default);
    Task<AppointmentDetailsResponse> CancelByPatientAsync(int id, string? reason, CancellationToken ct = default);
}

/// <summary>
/// Nasljeduje samo BaseService (citanje): termini se ne mijenjaju generickim Update/Delete,
/// nego kroz posebne akcije (zakazi, odobri, odbij, zavrsi, otkazi).
/// </summary>
public class AppointmentService : BaseService<AppointmentResponse, AppointmentSearchObject, Appointment>, IAppointmentService
{
    // SQL Server kodovi za narusen unique indeks / unique constraint.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly ICurrentUser _currentUser;
    private readonly IDoctorScheduleService _scheduleService;
    private readonly IPaymentService _paymentService;
    private readonly IAppointmentNotifier _notifier;

    public AppointmentService(MediBookDbContext context, IMapper mapper,
                              ICurrentUser currentUser, IDoctorScheduleService scheduleService,
                              IPaymentService paymentService, IAppointmentNotifier notifier)
        : base(context, mapper)
    {
        _currentUser = currentUser;
        _scheduleService = scheduleService;
        _paymentService = paymentService;
        _notifier = notifier;
    }

    // Liste i detalji
    protected override IQueryable<Appointment> AddFilter(AppointmentSearchObject search, IQueryable<Appointment> query)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            query = query.Where(a => a.PatientId == _currentUser.PatientId);
        }
        else if (_currentUser.IsInRole(Roles.Doctor))
        {
            query = query.Where(a => a.DoctorId == _currentUser.DoctorId);
        }

        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            var text = search.FTS.Trim();
            query = query.Where(a => 
                (a.Patient.User.FirstName + " " + a.Patient.User.LastName).Contains(text) ||
                (a.Doctor.User.FirstName + " " + a.Doctor.User.LastName).Contains(text));
        }

        if (search.DoctorId is not null)
        {
            query = query.Where(a => a.DoctorId == search.DoctorId);
        }
        if (search.PatientId is not null)
        {
            query = query.Where(a => a.PatientId == search.PatientId);
        }
        if (search.Status is not null)
        {
            var statusId = (int)search.Status.Value;
            query = query.Where(a => a.StatusId == statusId);
        }
        if (search.DateFrom is not null)
        {
            var from = search.DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= from);
        }
        if (search.DateTo is not null)
        {
            // "do 15.01." znaci cijeli 15.01., pa granica ide na pocetak 16.01.
            var to = search.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < to);
        }
        if (search.Upcoming is not null)
        {
            var now = DateTime.Now;
            query = search.Upcoming.Value
                ? query.Where(a => a.StartTime >= now)
                : query.Where(a => a.StartTime < now);
        }

        return query;
    }

    protected override IQueryable<Appointment> ApplyOrdering(AppointmentSearchObject search, IQueryable<Appointment> query) =>
        search.Upcoming == true
            ? query.OrderBy(a => a.StartTime)             // nadolazeci: najblizi prvi
            : query.OrderByDescending(a => a.StartTime);  // ostalo: najnoviji prvi

    public override async Task<AppointmentResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await base.GetByIdAsync(id, ct);
        EnsureCanView(item.PatientId, item.DoctorId);
        return item;
    }

    public async Task<AppointmentDetailsResponse> GetDetailsAsync(int id, CancellationToken ct = default)
    {
        var item = await Context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .ProjectToType<AppointmentDetailsResponse>(Mapper.Config)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"Termin s Id {id} ne postoji.");

        EnsureCanView(item.PatientId, item.DoctorId);
        return item;
    }

    /// <summary>Termin postoji, ali nije tvoj: 403 (AC T-022), a ne 404.</summary>
    private void EnsureCanView(int patientId, int doctorId)
    {
        if (_currentUser.IsInRole(Roles.Admin))
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Patient) && _currentUser.PatientId == patientId)
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Doctor) && _currentUser.DoctorId == doctorId)
        {
            return;
        }
        throw new ForbiddenException("Nemate pristup ovom terminu.");
    }

    // Zakazivanje
    public async Task<AppointmentDetailsResponse> CreateAsync(AppointmentInsertRequest request, CancellationToken ct = default)
    {
        var patientId = _currentUser.PatientId ?? throw new ForbiddenException("Samo pacijent može zakazati termin.");

        var doctor = await Context.Doctors
            .Where(d => d.Id == request.DoctorId && !d.IsDeleted)
            .Select(d => new { d.Id, d.ConsultationPrice })
            .FirstOrDefaultAsync(ct) ?? throw new RequestValidationException("doctorId", "Odabrani doktor ne postoji.");

        var start = NormalizeStart(request.StartTime!.Value);

        if(start <= DateTime.Now)
        {
            throw new RequestValidationException("startTime", "Termin mora biti u budućnosti.");
        }
        var slot = await _scheduleService.FindScheduleSlotAsync(doctor.Id, start, ct)
                    ?? throw new RequestValidationException("startTime", "Doktor ne radi u odabrano vrijeme. Odaberite jedan od ponuđenih termina.");
        
        const int pending = (int)AppointmentStatusEnum.Pending;
        const int confirmed = (int)AppointmentStatusEnum.Confirmed;

        // 2. Doktor ne smije imati drugi aktivan termin koji se preklapa.
        var doctorBusy = await Context.Appointments.AnyAsync(a =>
            a.DoctorId == doctor.Id &&
            (a.StatusId == pending || a.StatusId == confirmed) &&
            a.StartTime < slot.End && slot.Start < a.EndTime, ct);
        if (doctorBusy)
        {
            throw new ConflictException("Termin je u međuvremenu zauzet. Odaberite drugi termin.");
        }

        // 3. Pacijent ne smije biti na dva mjesta u isto vrijeme (kod bilo kojeg doktora).
        var patientBusy = await Context.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            (a.StatusId == pending || a.StatusId == confirmed) &&
            a.StartTime < slot.End && slot.Start < a.EndTime, ct);
        if (patientBusy)
        {
            throw new ConflictException("Već imate zakazan termin u to vrijeme.");
        }

        var now = DateTime.UtcNow;
        var appointment = new Appointment
        {
            PatientId = patientId,
            DoctorId = doctor.Id,
            StatusId = (int)AppointmentStatusEnum.Pending,
            StartTime = slot.Start,
            EndTime = slot.End,
            Reason = request.Reason.Trim(),
            Price = doctor.ConsultationPrice,
            CreatedAt = now
        };

        // Audit trag pocinje odmah (T-053): ko je kreirao i kada.
        appointment.StatusHistory.Add(new AppointmentStatusHistory
        {
            OldStatusId = null,
            NewStatusId = (int)AppointmentStatusEnum.Pending,
            ChangedByUserId = _currentUser.UserId,
            ChangedAt = now
        });

        Context.Appointments.Add(appointment);

        try
        {
            await Context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // Dva zahtjeva za isti slot u istom trenutku: oba prodju provjeru 2,
            // ali filtrirani unique indeks iz E1 pusti samo prvi INSERT.
            throw new ConflictException("Termin je upravo zauzet. Odaberite drugi termin.");
        }

        await _notifier.AppointmentCreatedAsync(appointment.Id, ct);

        return await GetDetailsAsync(appointment.Id, ct);
    }

    /// <summary>
    /// Vrijeme bez sekundi, kao lokalno vrijeme ordinacije.
    /// Ako klijent ipak posalje UTC ("...Z"), pretvori ga u lokalno.
    /// </summary>
    private static DateTime NormalizeStart(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
        {
            value = value.ToLocalTime();
        }
        return new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
    }

    // Prelazi statusa

    /// <summary>Jedino mjesto gdje su zapisana dozvoljena stanja: iz kojeg statusa u koji se smije preci.</summary>
    private static readonly Dictionary<AppointmentStatusEnum, AppointmentStatusEnum[]> AllowedTransitions = new()
    {
        [AppointmentStatusEnum.Pending] = [AppointmentStatusEnum.Confirmed, AppointmentStatusEnum.Cancelled],
        [AppointmentStatusEnum.Confirmed] = [AppointmentStatusEnum.Completed, AppointmentStatusEnum.Cancelled],
        [AppointmentStatusEnum.Cancelled] = [],
        [AppointmentStatusEnum.Completed] = [],
    };

    public Task<AppointmentDetailsResponse> ConfirmAsync(int id, CancellationToken ct = default)
        => ChangeStatusAsync(id, AppointmentStatusEnum.Confirmed, reason: null, ct);

    public Task<AppointmentDetailsResponse> RejectAsync(int id, string reason, CancellationToken ct = default)
        => ChangeStatusAsync(id, AppointmentStatusEnum.Cancelled, reason, ct);

    public Task<AppointmentDetailsResponse> CompleteAsync(int id, CancellationToken ct = default)
        => ChangeStatusAsync(id, AppointmentStatusEnum.Completed, reason: null, ct);

    public Task<AppointmentDetailsResponse> CancelByPatientAsync(int id, string? reason, CancellationToken ct = default)
        => ChangeStatusAsync(id, AppointmentStatusEnum.Cancelled,
                             string.IsNullOrWhiteSpace(reason) ? "Otkazao pacijent." : reason, ct);

    private async Task<AppointmentDetailsResponse> ChangeStatusAsync(
        int id, AppointmentStatusEnum target, string? reason, CancellationToken ct)
    {
        var appointment = await Context.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
                          ?? throw new NotFoundException($"Termin s Id {id} ne postoji.");

        EnsureCanView(appointment.PatientId, appointment.DoctorId);

        var current = (AppointmentStatusEnum)appointment.StatusId;

        if (!AllowedTransitions[current].Contains(target))
        {
            var names = await Context.AppointmentStatuses.AsNoTracking()
                .ToDictionaryAsync(s => s.Id, s => s.Name, ct);
            throw new UserException(
                $"Termin u statusu '{names[(int)current]}' ne može preći u status '{names[(int)target]}'.");
        }

        if (_currentUser.IsInRole(Roles.Patient))
        {
            if (target != AppointmentStatusEnum.Cancelled)
            {
                throw new ForbiddenException("Pacijent može samo otkazati termin.");
            }
            if (current != AppointmentStatusEnum.Pending)
            {
                throw new UserException("Možete otkazati samo termin koji još nije potvrđen. Za potvrđen termin kontaktirajte ordinaciju.");
            }
        }
        else if (target == AppointmentStatusEnum.Cancelled && string.IsNullOrWhiteSpace(reason))
        {
            throw new RequestValidationException("reason", "Razlog odbijanja je obavezan.");
        }

        var now = DateTime.Now;
        if (target == AppointmentStatusEnum.Confirmed && appointment.StartTime <= now)
        {
            throw new UserException("Termin je već počeo ili prošao i ne može se potvrditi.");
        }
        if (target == AppointmentStatusEnum.Completed && appointment.StartTime > now)
        {
            throw new UserException("Termin se može označiti kao završen tek nakon što počne.");
        }

        var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        appointment.StatusId = (int)target;
        if (target == AppointmentStatusEnum.Cancelled)
        {
            appointment.CancellationReason = cleanReason;
        }

        Context.AppointmentStatusHistory.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            OldStatusId = (int)current,
            NewStatusId = (int)target,
            ChangedByUserId = _currentUser.UserId,
            ChangedAt = DateTime.UtcNow,
            Reason = cleanReason
        });

        try
        {
            await Context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // RowVersion se promijenio od ucitavanja: neko drugi je u medjuvremenu izmijenio termin.
            throw new ConflictException("Termin je u međuvremenu izmijenio neko drugi. Osvježite prikaz i pokušajte ponovo.");
        }

        if (target == AppointmentStatusEnum.Cancelled && appointment.IsPaid)
        {
            await _paymentService.RefundAppointmentAsync(appointment.Id, ct);
        }

        // Odbijanje/otkazivanje od strane doktora ili admina -> email pacijentu s razlogom (T-094).
        if (target == AppointmentStatusEnum.Cancelled && !_currentUser.IsInRole(Roles.Patient))
        {
            await _notifier.AppointmentRejectedAsync(appointment.Id, cleanReason!, ct);
        }

        return await GetDetailsAsync(appointment.Id, ct);
    }
}