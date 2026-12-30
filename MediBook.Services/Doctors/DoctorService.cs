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
using MedicBook.Services.Files;
using MedicBook.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Doctors;

public interface IDoctorService
    : ICRUDService<DoctorResponse, DoctorSearchObject, DoctorInsertRequest, DoctorUpdateRequest>
{
    Task SetImageAsync(int doctorId, byte[] data, CancellationToken ct = default);
    Task<FileContent> GetImageAsync(int doctorId, CancellationToken ct = default);
    Task DeleteImageAsync(int doctorId, CancellationToken ct = default);
}

public class DoctorService
    : BaseCRUDService<DoctorResponse, DoctorSearchObject, Doctor, DoctorInsertRequest, DoctorUpdateRequest>,
      IDoctorService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public DoctorService(MediBookDbContext context, IMapper mapper, UserManager<ApplicationUser> userManager)
        : base(context, mapper)
    {
        _userManager = userManager;
    }

    protected override string EntityDisplayName => "Doktor";

    // Citanje: pretraga, filteri, sortiranje
    protected override IQueryable<Doctor> AddFilter(DoctorSearchObject search, IQueryable<Doctor> query)
    {
        // Obrisani (soft delete) doktori se nikad ne prikazuju u listi ni pretrazi.
        query = query.Where(d => !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search.FTS))
        {
            var text = search.FTS.Trim();
            query = query.Where(d =>
                (d.User.FirstName + " " + d.User.LastName).Contains(text) ||
                d.Specialization.Name.Contains(text) ||
                d.City.Name.Contains(text));
        }

        if (search.SpecializationId is not null)
        {
            query = query.Where(d => d.SpecializationId == search.SpecializationId);
        }
        if (search.CityId is not null)
        {
            query = query.Where(d => d.CityId == search.CityId);
        }
        if (search.MinRating is not null)
        {
            query = query.Where(d => d.AvgRating >= search.MinRating);
        }
        if (search.MinPrice is not null)
        {
            query = query.Where(d => d.ConsultationPrice >= search.MinPrice);
        }
        if (search.MaxPrice is not null)
        {
            query = query.Where(d => d.ConsultationPrice <= search.MaxPrice);
        }

        return query;
    }

    protected override IQueryable<Doctor> ApplyOrdering(DoctorSearchObject search, IQueryable<Doctor> query) => search.SortBy switch
    {
        DoctorSortBy.RatingDesc => query.OrderByDescending(d => d.AvgRating).ThenByDescending(d => d.ReviewCount),
        DoctorSortBy.PriceAsc => query.OrderBy(d => d.ConsultationPrice).ThenBy(d => d.User.LastName),
        DoctorSortBy.PriceDesc => query.OrderByDescending(d => d.ConsultationPrice).ThenBy(d => d.User.LastName),
        _ => query.OrderBy(d => d.User.LastName).ThenBy(d => d.User.FirstName)
    };

    public override async Task<DoctorResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        if (!await Context.Doctors.AnyAsync(d => d.Id == id && !d.IsDeleted, ct))
        {
            throw new NotFoundException($"Doktor s Id {id} ne postoji.");
        }
        return await base.GetByIdAsync(id, ct);
    }

    // Dodavanje: korisnik + uloga + profil u jednoj transakciji
    public override async Task<DoctorResponse> InsertAsync(DoctorInsertRequest request, CancellationToken ct = default)
    {
        await ValidateReferencesAsync(request.SpecializationId!.Value, request.CityId!.Value, ct);

        var strategy = Context.Database.CreateExecutionStrategy();
        var doctorId = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(ct);

            var user = new ApplicationUser
            {
                UserName = request.UserName.Trim(),
                Email = request.Email.Trim(),
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                PhoneNumber = Clean(request.PhoneNumber)
            };

            AuthService.ThrowIfFailed(await _userManager.CreateAsync(user, request.Password));
            AuthService.ThrowIfFailed(await _userManager.AddToRoleAsync(user, Roles.Doctor));

            var doctor = new Doctor
            {
                UserId = user.Id,
                SpecializationId = request.SpecializationId!.Value,
                CityId = request.CityId!.Value,
                OfficeAddress = Clean(request.OfficeAddress),
                Biography = Clean(request.Biography),
                ConsultationPrice = request.ConsultationPrice!.Value
            };
            Context.Doctors.Add(doctor);
            await Context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
            return doctor.Id;
        });

        return await GetByIdAsync(doctorId, ct);
    }

    // Izmjena: profil i korisnik; lozinka samo ako je poslana
    public override async Task<DoctorResponse> UpdateAsync(int id, DoctorUpdateRequest request, CancellationToken ct = default)
    {
        var doctor = await Context.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, ct)
            ?? throw new NotFoundException($"Doktor s Id {id} ne postoji.");

        await ValidateReferencesAsync(request.SpecializationId!.Value, request.CityId!.Value, ct);

        var strategy = Context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(ct);

            var user = doctor.User;
            user.FirstName = request.FirstName.Trim();
            user.LastName = request.LastName.Trim();
            user.PhoneNumber = Clean(request.PhoneNumber);

            var newEmail = request.Email.Trim();
            if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                // SetEmailAsync provjeri jedinstvenost i azurira NormalizedEmail.
                AuthService.ThrowIfFailed(await _userManager.SetEmailAsync(user, newEmail));
            }

            if (!string.IsNullOrEmpty(request.NewPassword))
            {
                // Admin postavlja novu lozinku bez stare. Mijenja i SecurityStamp,
                // pa se doktor mora ponovo prijaviti na svim uredjajima.
                AuthService.ThrowIfFailed(await _userManager.RemovePasswordAsync(user));
                AuthService.ThrowIfFailed(await _userManager.AddPasswordAsync(user, request.NewPassword), passwordField: "newPassword");
            }

            doctor.SpecializationId = request.SpecializationId!.Value;
            doctor.CityId = request.CityId!.Value;
            doctor.OfficeAddress = Clean(request.OfficeAddress);
            doctor.Biography = Clean(request.Biography);
            doctor.ConsultationPrice = request.ConsultationPrice!.Value;

            await Context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });

        return await GetByIdAsync(id, ct);
    }

    // Brisanje: soft delete, ali samo bez aktivnih buducih termina
    public override async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var doctor = await Context.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, ct)
            ?? throw new NotFoundException($"Doktor s Id {id} ne postoji.");

        var now = DateTime.Now;
        var activeAppointments = await Context.Appointments.CountAsync(a =>
            a.DoctorId == id &&
            a.StartTime > now &&
            (a.StatusId == (int)AppointmentStatusEnum.Pending || a.StatusId == (int)AppointmentStatusEnum.Confirmed), ct);

        if (activeAppointments > 0)
        {
            throw new UserException(
                $"Doktor ima {activeAppointments} zakazanih termina (na čekanju ili potvrđenih) i ne može se obrisati. Prvo otkažite te termine.");
        }

        doctor.IsDeleted = true;
        doctor.User.IsActive = false;   // blokira login i ponistava postojece tokene (JwtEvents provjerava IsActive)

        await Context.SaveChangesAsync(ct);
    }

    // Slika
    public async Task SetImageAsync(int doctorId, byte[] data, CancellationToken ct = default)
    {
        var doctor = await Context.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted, ct)
                     ?? throw new NotFoundException($"Doktor s Id {doctorId} ne postoji.");

        doctor.ImageContentType = FileValidator.ValidateImage(data);
        doctor.Image = data;
        await Context.SaveChangesAsync(ct);
    }

    public async Task<FileContent> GetImageAsync(int doctorId, CancellationToken ct = default)
    {
        var image = await Context.Doctors
            .Where(d => d.Id == doctorId && d.Image != null)
            .Select(d => new { d.Image, d.ImageContentType })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Doktor nema sliku.");

        return new FileContent(image.Image!, image.ImageContentType ?? "image/jpeg");
    }

    public async Task DeleteImageAsync(int doctorId, CancellationToken ct = default)
    {
        var doctor = await Context.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId && !d.IsDeleted, ct)
                     ?? throw new NotFoundException($"Doktor s Id {doctorId} ne postoji.");

        doctor.Image = null;
        doctor.ImageContentType = null;
        await Context.SaveChangesAsync(ct);
    }

    // Pomocne
    private async Task ValidateReferencesAsync(int specializationId, int cityId, CancellationToken ct)
    {
        if (!await Context.Specializations.AnyAsync(s => s.Id == specializationId, ct))
        {
            throw new RequestValidationException("specializationId", "Odabrana specijalizacija ne postoji.");
        }
        if (!await Context.Cities.AnyAsync(c => c.Id == cityId, ct))
        {
            throw new RequestValidationException("cityId", "Odabrani grad ne postoji.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}