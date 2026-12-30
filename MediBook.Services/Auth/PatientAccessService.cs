using MedicBook.Model.Constants;
using MedicBook.Model.Exceptions;
using MedicBook.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Auth;

/// <summary>
/// Ko smije vidjeti medicinske podatke kojeg pacijenta. Koriste ga zapisi, recepti i dokumenti,
/// pa je pravilo (P-01) zapisano na jednom mjestu.
/// </summary>
public interface IPatientAccessService
{
    /// <summary>Doktor "lijeci" pacijenta ako s njim ima ili je imao bilo koji termin.</summary>
    Task<bool> DoctorTreatsPatientAsync(int doctorId, int patientId, CancellationToken ct = default);

    /// <summary>Admin, sam pacijent ili doktor koji ga lijeci. Inace 403.</summary>
    Task EnsureCanViewPatientAsync(int patientId, CancellationToken ct = default);
}

public class PatientAccessService : IPatientAccessService
{
    private readonly MediBookDbContext _db;
    private readonly ICurrentUser _currentUser;

    public PatientAccessService(MediBookDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public Task<bool> DoctorTreatsPatientAsync(int doctorId, int patientId, CancellationToken ct = default)
        => _db.Appointments.AnyAsync(a => a.DoctorId == doctorId && a.PatientId == patientId, ct);

    public async Task EnsureCanViewPatientAsync(int patientId, CancellationToken ct = default)
    {
        if (_currentUser.IsInRole(Roles.Admin))
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Patient) && _currentUser.PatientId == patientId)
        {
            return;
        }
        if (_currentUser.IsInRole(Roles.Doctor) && _currentUser.DoctorId is int doctorId
            && await DoctorTreatsPatientAsync(doctorId, patientId, ct))
        {
            return;
        }

        throw new ForbiddenException("Nemate pristup medicinskim podacima ovog pacijenta.");
    }
}