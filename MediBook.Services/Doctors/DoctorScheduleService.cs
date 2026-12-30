using Mapster;
using MapsterMapper;
using MedicBook.Model.Constants;
using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Services.Auth;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Doctors;

public interface IDoctorScheduleService
{
    Task<List<DoctorScheduleResponse>> GetForDoctorAsync(int doctorId, CancellationToken ct = default);
    Task<DoctorScheduleResponse> InsertAsync(int doctorId, DoctorScheduleUpsertRequest request, CancellationToken ct = default);
    Task<DoctorScheduleResponse> UpdateAsync(int doctorId, int scheduleId, DoctorScheduleUpsertRequest request, CancellationToken ct = default);
    Task DeleteAsync(int doctorId, int scheduleId, CancellationToken ct = default);
    Task<List<AvailableSlotResponse>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default);
    Task<TimeSlot?> FindScheduleSlotAsync(int doctorId, DateTime start, CancellationToken ct = default);
}

/// <summary>
/// Ne nasljeduje BaseCRUDService: raspored uvijek pripada jednom doktoru (ruta /doctors/{id}/schedules),
/// nema paginacije ni pretrage, a izmjene traze provjeru vlasnistva.
/// </summary>
public class DoctorScheduleService : IDoctorScheduleService
{
    private readonly MediBookDbContext _db;
    private readonly IMapper _mapper;
    private readonly ICurrentUser _currentUser;

    public DoctorScheduleService(MediBookDbContext db, IMapper mapper, ICurrentUser currentUser)
    {
        _db = db;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    // Raspored 
    public async Task<List<DoctorScheduleResponse>> GetForDoctorAsync(int doctorId, CancellationToken ct = default)
    {
        await EnsureDoctorExistsAsync(doctorId, ct);

        var schedules = await _db.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId)
            .ProjectToType<DoctorScheduleResponse>(_mapper.Config)
            .ToListAsync(ct);

        // Sedmica pocinje ponedjeljkom (u .NET-u je Sunday = 0, pa ga pomjeramo na kraj).
        return schedules
            .OrderBy(s => ((int)s.DayOfWeek + 6) % 7)
            .ThenBy(s => s.StartTime)
            .ToList();
    }

    public async Task<DoctorScheduleResponse> InsertAsync(int doctorId, DoctorScheduleUpsertRequest request, CancellationToken ct = default)
    {
        EnsureCanManage(doctorId);
        await EnsureDoctorExistsAsync(doctorId, ct);

        var schedule = new DoctorSchedule { DoctorId = doctorId };
        await ApplyAndValidateAsync(schedule, request, ct);

        _db.DoctorSchedules.Add(schedule);
        await _db.SaveChangesAsync(ct);

        return _mapper.Map<DoctorScheduleResponse>(schedule);
    }

    public async Task<DoctorScheduleResponse> UpdateAsync(int doctorId, int scheduleId, DoctorScheduleUpsertRequest request, CancellationToken ct = default)
    {
        EnsureCanManage(doctorId);

        var schedule = await FindScheduleAsync(doctorId, scheduleId, ct);
        await ApplyAndValidateAsync(schedule, request, ct);

        await _db.SaveChangesAsync(ct);

        return _mapper.Map<DoctorScheduleResponse>(schedule);
    }

    public async Task DeleteAsync(int doctorId, int scheduleId, CancellationToken ct = default)
    {
        EnsureCanManage(doctorId);

        var schedule = await FindScheduleAsync(doctorId, scheduleId, ct);

        // Vec zakazani termini ostaju vazeci; interval samo prestaje nuditi NOVE slotove.
        _db.DoctorSchedules.Remove(schedule);
        await _db.SaveChangesAsync(ct);
    }

    // Slobodni termini
    public async Task<List<AvailableSlotResponse>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default)
    {
        await EnsureDoctorExistsAsync(doctorId, ct);

        var dayOfWeek = date.DayOfWeek;
        var intervals = await _db.DoctorSchedules
            .Where(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek)
            .Select(s => new ScheduleInterval(s.StartTime, s.EndTime, s.SlotDurationMinutes))
            .ToListAsync(ct);

        // Dan bez rasporeda: prazna lista, ne greska
        if (intervals.Count == 0)
        {
            return [];
        }

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // Samo aktivni termini zauzimaju slot; otkazani i zavrseni ne.
        var booked = await _db.Appointments
            .Where(a => a.DoctorId == doctorId
                        && a.StartTime < dayEnd && a.EndTime > dayStart
                        && (a.StatusId == (int)AppointmentStatusEnum.Pending || a.StatusId == (int)AppointmentStatusEnum.Confirmed))
            .Select(a => new TimeSlot(a.StartTime, a.EndTime))
            .ToListAsync(ct);

        return SlotCalculator.GetAvailableSlots(date, intervals, booked, DateTime.Now)
            .Select(s => new AvailableSlotResponse { StartTime = s.Start, EndTime = s.End })
            .ToList();
    }

    public async Task<TimeSlot> FindScheduleSlotAsync(int doctorId, DateTime start, CancellationToken ct = default)
    {
        var date = DateOnly.FromDateTime(start);
        var dayOfWeek = date.DayOfWeek;

        var intervals = await _db.DoctorSchedules
            .Where(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek)
            .Select(s => new ScheduleInterval(s.StartTime, s.EndTime, s.SlotDurationMinutes))
            .ToListAsync(ct);
    
        return SlotCalculator.GetAvailableSlots(date, intervals, [], DateTime.MinValue)
            .FirstOrDefault(s => s.Start == start);
    }

    // Validacija i pomocne funkcije
    private async Task ApplyAndValidateAsync(DoctorSchedule schedule, DoctorScheduleUpsertRequest request, CancellationToken ct)
    {
        // Sekunde nas ne zanimaju: "08:00:37" postaje "08:00".
        var start = new TimeOnly(request.StartTime!.Value.Hour, request.StartTime.Value.Minute);
        var end = new TimeOnly(request.EndTime!.Value.Hour, request.EndTime.Value.Minute);
        var duration = request.SlotDurationMinutes!.Value;
        var day = request.DayOfWeek!.Value;

        if (start >= end)
        {
            throw new RequestValidationException("endTime", "Kraj radnog vremena mora biti nakon početka.");
        }

        var totalMinutes = (int)(end - start).TotalMinutes;
        if (totalMinutes % duration != 0)
        {
            throw new RequestValidationException("slotDurationMinutes",
                $"Interval od {totalMinutes} min nije djeljiv trajanjem termina od {duration} min. Npr. za 08:00-14:00 koristite 15, 20, 30 ili 60 min.");
        }

        // Preklapanje s drugim intervalom istog doktora u istom danu (sam sebe ne racuna).
        var overlaps = await _db.DoctorSchedules.AnyAsync(s =>
            s.DoctorId == schedule.DoctorId &&
            s.DayOfWeek == day &&
            s.Id != schedule.Id &&
            s.StartTime < end && start < s.EndTime, ct);

        if (overlaps)
        {
            throw new RequestValidationException("startTime", "Interval se preklapa s postojećim radnim vremenom za taj dan.");
        }

        schedule.DayOfWeek = day;
        schedule.StartTime = start;
        schedule.EndTime = end;
        schedule.SlotDurationMinutes = duration;
    }

    /// <summary>Admin mijenja svaciji raspored, doktor samo svoj.</summary>
    private void EnsureCanManage(int doctorId)
    {
        if (_currentUser.IsInRole(Roles.Admin))
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Doctor) && _currentUser.DoctorId == doctorId)
        {
            return;
        }
        throw new ForbiddenException("Možete mijenjati samo svoje radno vrijeme.");
    }

    private async Task EnsureDoctorExistsAsync(int doctorId, CancellationToken ct)
    {
        if (!await _db.Doctors.AnyAsync(d => d.Id == doctorId && !d.IsDeleted, ct))
        {
            throw new NotFoundException($"Doktor s Id {doctorId} ne postoji.");
        }
    }

    private async Task<DoctorSchedule> FindScheduleAsync(int doctorId, int scheduleId, CancellationToken ct) =>
        await _db.DoctorSchedules.FirstOrDefaultAsync(s => s.Id == scheduleId && s.DoctorId == doctorId, ct)
        ?? throw new NotFoundException("Interval radnog vremena ne postoji.");
        
}