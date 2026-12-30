using MapsterMapper;
using MedicBook.Model.Constants;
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

namespace MediBook.Services.Prescriptions;

public interface IPrescriptionService : IService<PrescriptionResponse, PrescriptionSearchObject>
{
    Task<PrescriptionResponse> CreateAsync(PrescriptionInsertRequest request, CancellationToken ct = default);
}

/// <summary>Samo citanje + izdavanje. Izdat recept se ne mijenja ni ne brise (vidi korak 3).</summary>
public class PrescriptionService : BaseService<PrescriptionResponse, PrescriptionSearchObject, Prescription>, IPrescriptionService
{
    private readonly ICurrentUser _currentUser;
    private readonly IPatientAccessService _patientAccess;

    public PrescriptionService(MediBookDbContext context, IMapper mapper,
                               ICurrentUser currentUser, IPatientAccessService patientAccess)
        : base(context, mapper)
    {
        _currentUser = currentUser;
        _patientAccess = patientAccess;
    }

    protected override string EntityDisplayName => "Recept";

    protected override IQueryable<Prescription> AddFilter(PrescriptionSearchObject search, IQueryable<Prescription> query)
    {
        if (_currentUser.IsInRole(Roles.Patient))
        {
            var patientId = _currentUser.PatientId;
            query = query.Where(p => p.PatientId == patientId);
        }
        else if (_currentUser.IsInRole(Roles.Doctor))
        {
            var doctorId = _currentUser.DoctorId;
            query = query.Where(p => Context.Appointments.Any(a => a.DoctorId == doctorId && a.PatientId == p.PatientId));
        }

        if (search.PatientId is not null)
        {
            query = query.Where(p => p.PatientId == search.PatientId);
        }
        if (search.DoctorId is not null)
        {
            query = query.Where(p => p.DoctorId == search.DoctorId);
        }
        if (search.MedicalRecordId is not null)
        {
            query = query.Where(p => p.MedicalRecordId == search.MedicalRecordId);
        }

        return query;
    }

    protected override IQueryable<Prescription> ApplyOrdering(IQueryable<Prescription> query) => query.OrderByDescending(p => p.IssuedAt);

    public override async Task<PrescriptionResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await base.GetByIdAsync(id, ct);
        await _patientAccess.EnsureCanViewPatientAsync(item.PatientId, ct);
        return item;
    }

    // Izdavanje recepta
    public async Task<PrescriptionResponse> CreateAsync(PrescriptionInsertRequest request, CancellationToken ct = default)
    {
        var doctorId = _currentUser.DoctorId
                       ?? throw new ForbiddenException("Samo doktor može izdati recept.");
        var patientId = request.PatientId!.Value;

        if (!await Context.Patients.AnyAsync(p => p.Id == patientId, ct))
        {
            throw new RequestValidationException("patientId", "Pacijent ne postoji.");
        }
        if (!await _patientAccess.DoctorTreatsPatientAsync(doctorId, patientId, ct))
        {
            throw new ForbiddenException("Možete izdati recept samo svom pacijentu.");
        }
        if (request.MedicalRecordId is not null &&
            !await Context.MedicalRecords.AnyAsync(r => r.Id == request.MedicalRecordId && r.PatientId == patientId, ct))
        {
            throw new RequestValidationException("medicalRecordId", "Medicinski zapis ne postoji ili ne pripada ovom pacijentu.");
        }

        var prescription = new Prescription
        {
            PatientId = patientId,
            DoctorId = doctorId,
            MedicalRecordId = request.MedicalRecordId,
            IssuedAt = DateTime.UtcNow,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
        };

        foreach (var item in request.Items)
        {
            prescription.Items.Add(new PrescriptionItem
            {
                MedicationName = item.MedicationName.Trim(),
                Dosage = item.Dosage.Trim(),
                Instructions = string.IsNullOrWhiteSpace(item.Instructions) ? null : item.Instructions.Trim()
            });
        }

        // Recept i sve stavke: jedan SaveChanges = jedna transakcija (AC T-061).
        Context.Prescriptions.Add(prescription);
        await Context.SaveChangesAsync(ct);

        return await GetByIdAsync(prescription.Id, ct);
    }
}