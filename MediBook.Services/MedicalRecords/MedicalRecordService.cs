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
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.MedicalRecords;

public interface IMedicalRecordService
    : ICRUDService<MedicalRecordResponse, MedicalRecordSearchObject, MedicalRecordInsertRequest, MedicalRecordUpdateRequest>
{
}

public class MedicalRecordService
    : BaseCRUDService<MedicalRecordResponse, MedicalRecordSearchObject, MedicalRecord, MedicalRecordInsertRequest, MedicalRecordUpdateRequest>,
      IMedicalRecordService
{
    private readonly ICurrentUser _currentUser;
    private readonly IPatientAccessService _patientAccess;

    public MedicalRecordService(MediBookDbContext context, IMapper mapper,
                                ICurrentUser currentUser, IPatientAccessService patientAccess)
        : base(context, mapper)
    {
        _currentUser = currentUser;
        _patientAccess = patientAccess;
    }

    protected override string EntityDisplayName => "Medicinski zapis";

    // Citanje
    protected override IQueryable<MedicalRecord> AddFilter(MedicalRecordSearchObject search, IQueryable<MedicalRecord> query)
    {
        // Vlasnistvo (P-01): pacijent svoje, doktor pacijente koje lijeci, admin sve.
        if (_currentUser.IsInRole(Roles.Patient))
        {
            var patientId = _currentUser.PatientId;
            query = query.Where(r => r.PatientId == patientId);
        }
        else if (_currentUser.IsInRole(Roles.Doctor))
        {
            var doctorId = _currentUser.DoctorId;
            query = query.Where(r => Context.Appointments.Any(a => a.DoctorId == doctorId && a.PatientId == r.PatientId));
        }

        if (search.PatientId is not null)
        {
            query = query.Where(r => r.PatientId == search.PatientId);
        }
        if (search.DoctorId is not null)
        {
            query = query.Where(r => r.DoctorId == search.DoctorId);
        }
        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            var text = search.FTS.Trim();
            query = query.Where(r => r.Diagnosis.Contains(text) || (r.Findings != null && r.Findings.Contains(text)));
        }

        return query;
    }

    // Historija: najnovije prvo.
    protected override IQueryable<MedicalRecord> ApplyOrdering(IQueryable<MedicalRecord> query) => query.OrderByDescending(r => r.CreatedAt);

    public override async Task<MedicalRecordResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await base.GetByIdAsync(id, ct);
        await _patientAccess.EnsureCanViewPatientAsync(item.PatientId, ct);
        return item;
    }

    // Unos: samo doktor, samo za svog pacijenta
    protected override async Task BeforeInsertAsync(MedicalRecordInsertRequest request, MedicalRecord entity, CancellationToken ct)
    {
        var doctorId = _currentUser.DoctorId
                       ?? throw new ForbiddenException("Samo doktor može unositi medicinske zapise.");

        entity.DoctorId = doctorId;
        entity.CreatedAt = DateTime.UtcNow;
        Normalize(entity);

        if (!await Context.Patients.AnyAsync(p => p.Id == entity.PatientId, ct))
        {
            throw new RequestValidationException("patientId", "Pacijent ne postoji.");
        }

        if (entity.AppointmentId is not null)
        {
            await ValidateAppointmentAsync(entity, doctorId, ct);
        }
        else if (!await _patientAccess.DoctorTreatsPatientAsync(doctorId, entity.PatientId, ct))
        {
            throw new ForbiddenException("Možete unositi zapise samo za svoje pacijente.");
        }
    }

    private async Task ValidateAppointmentAsync(MedicalRecord entity, int doctorId, CancellationToken ct)
    {
        var appointment = await Context.Appointments
            .Where(a => a.Id == entity.AppointmentId)
            .Select(a => new { a.PatientId, a.DoctorId, a.StatusId })
            .FirstOrDefaultAsync(ct)
            ?? throw new RequestValidationException("appointmentId", "Termin ne postoji.");

        if (appointment.DoctorId != doctorId || appointment.PatientId != entity.PatientId)
        {
            throw new RequestValidationException("appointmentId", "Termin ne pripada vama ili odabranom pacijentu.");
        }

        // Nalaz se pise tokom ili nakon pregleda: termin mora biti potvrdjen ili zavrsen.
        if (appointment.StatusId != (int)AppointmentStatusEnum.Confirmed &&
            appointment.StatusId != (int)AppointmentStatusEnum.Completed)
        {
            throw new RequestValidationException("appointmentId", "Zapis se može unijeti samo za potvrđen ili završen termin.");
        }

        // Najvise jedan zapis po pregledu (unique indeks iz E1); ovdje s jasnom porukom.
        if (await Context.MedicalRecords.AnyAsync(r => r.AppointmentId == entity.AppointmentId, ct))
        {
            throw new ConflictException("Za ovaj termin već postoji medicinski zapis. Uredite postojeći.");
        }
    }

    // Izmjena i brisanje: samo autor
    protected override Task BeforeUpdateAsync(MedicalRecordUpdateRequest request, MedicalRecord entity, CancellationToken ct)
    {
        EnsureAuthor(entity);
        entity.UpdatedAt = DateTime.UtcNow;
        Normalize(entity);
        return Task.CompletedTask;
    }

    protected override async Task BeforeDeleteAsync(MedicalRecord entity, CancellationToken ct)
    {
        EnsureAuthor(entity);

        if (await Context.Prescriptions.AnyAsync(p => p.MedicalRecordId == entity.Id, ct))
        {
            throw new UserException("Uz ovaj zapis su izdati recepti, pa se ne može obrisati.");
        }
    }

    private void EnsureAuthor(MedicalRecord entity)
    {
        if (entity.DoctorId != _currentUser.DoctorId)
        {
            throw new ForbiddenException("Možete mijenjati samo zapise koje ste vi unijeli.");
        }
    }

    private static void Normalize(MedicalRecord entity)
    {
        entity.Diagnosis = entity.Diagnosis.Trim();
        entity.Findings = string.IsNullOrWhiteSpace(entity.Findings) ? null : entity.Findings.Trim();
        entity.Therapy = string.IsNullOrWhiteSpace(entity.Therapy) ? null : entity.Therapy.Trim();
    }
}