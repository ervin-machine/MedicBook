using MedicBook.Model.Constants;
using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests.Auth;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Auth;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Pogrešno korisničko ime ili lozinka.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MediBookDbContext _db;

    public AuthService(UserManager<ApplicationUser> userManager, MediBookDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    // Registracija
    public async Task<AuthUserInfo> RegisterPatientAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await ValidateRegistrationAsync(request, ct);

        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var user = new ApplicationUser
            {
                UserName = request.UserName.Trim(),
                Email = request.Email.Trim(),
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                PhoneNumber = request.PhoneNumber?.Trim()
            };

            ThrowIfFailed(await _userManager.CreateAsync(user, request.Password));
            ThrowIfFailed(await _userManager.AddToRoleAsync(user, Roles.Patient));

            var patient = new Patient
            {
                UserId = user.Id,
                DateOfBirth = request.DateOfBirth!.Value,
                CityId = request.CityId!.Value,
                BloodTypeId = request.BloodTypeId,
                Address = request.Address?.Trim()
            };
            _db.Patients.Add(patient);
            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return new AuthUserInfo(user.Id, user.FirstName, user.LastName, [Roles.Patient],
                                    patient.Id, null, user.SecurityStamp ?? string.Empty);
        });
    }

    private async Task ValidateRegistrationAsync(RegisterRequest request, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dateOfBirth = request.DateOfBirth!.Value;

        if (dateOfBirth > today)
        {
            throw new RequestValidationException("dateOfBirth", "Datum rođenja ne može biti u budućnosti.");
        }
        if (dateOfBirth < today.AddYears(-120))
        {
            throw new RequestValidationException("dateOfBirth", "Datum rođenja nije ispravan.");
        }
        if (!await _db.Cities.AnyAsync(c => c.Id == request.CityId, ct))
        {
            throw new RequestValidationException("cityId", "Odabrani grad ne postoji.");
        }
        if (request.BloodTypeId is not null && !await _db.BloodTypes.AnyAsync(b => b.Id == request.BloodTypeId, ct))
        {
            throw new RequestValidationException("bloodTypeId", "Odabrana krvna grupa ne postoji.");
        }
    }

    // Login
    public async Task<AuthUserInfo> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var login = request.UserName.Trim();

        var user = await _userManager.FindByNameAsync(login)
                   ?? await _userManager.FindByEmailAsync(login);

        if (user is null || !user.IsActive || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var info = await BuildUserInfoAsync(user, ct);
        EnsureAppAccess(request.ClientApp!.Value, info.Roles);

        return info;
    }

    // Logout
    public async Task LogoutAsync(int userId, string tokenId, DateTime tokenExpiresAt, CancellationToken ct = default)
    {
        // Usput obrisi istekle zapise: istekao token ionako ne prolazi provjeru roka.
        await _db.RevokedTokens
            .Where(t => t.ExpiresAt < DateTime.UtcNow)
            .ExecuteDeleteAsync(ct);

        if (await _db.RevokedTokens.AnyAsync(t => t.Jti == tokenId, ct))
        {
            return;
        }

        _db.RevokedTokens.Add(new RevokedToken
        {
            Jti = tokenId,
            UserId = userId,
            ExpiresAt = tokenExpiresAt
        });
        await _db.SaveChangesAsync(ct);
    }

    // Promjena lozinke
    public async Task<AuthUserInfo> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
                   ?? throw new UnauthorizedException("Niste prijavljeni.");

        // Provjeri staru lozinku, validira novu po pravilima, snimi hash i promijeni SecurityStamp.
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        ThrowIfFailed(result, passwordField: "newPassword");

        // Novi SecurityStamp ulazi u novi token; svi stari tokeni time postaju nevazeci.
        return await BuildUserInfoAsync(user, ct);
    }

    // Zajednicko
    /// <summary>Uloge, patientId i doctorId: sve sto ide u token. Koriste ga login i promjena lozinke.</summary>
    private async Task<AuthUserInfo> BuildUserInfoAsync(ApplicationUser user, CancellationToken ct)
    {
        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        var patientId = await _db.Patients
            .Where(p => p.UserId == user.Id)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(ct);

        var doctor = await _db.Doctors
            .Where(d => d.UserId == user.Id)
            .Select(d => new { d.Id, d.IsDeleted })
            .FirstOrDefaultAsync(ct);

        // Obrisan (soft delete) doktor vise nema pristup.
        if (doctor is { IsDeleted: true })
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        return new AuthUserInfo(user.Id, user.FirstName, user.LastName, roles,
                                patientId, doctor?.Id, user.SecurityStamp ?? string.Empty);
    }

    private static void EnsureAppAccess(ClientApp app, IReadOnlyCollection<string> roles)
    {
        var allowed = app switch
        {
            ClientApp.Desktop => roles.Contains(Roles.Admin) || roles.Contains(Roles.Doctor),
            ClientApp.Mobile => roles.Contains(Roles.Patient),
            _ => false
        };

        if (!allowed)
        {
            var appName = app == ClientApp.Desktop ? "desktop" : "mobilnoj";
            throw new ForbiddenException($"Ovaj korisnik nema pristup {appName} aplikaciji.");
        }
    }

    /// <summary>Identity greske u nas format, s greskama po polju.</summary>
    internal static void ThrowIfFailed(IdentityResult result, string passwordField = "password")
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(e => FieldFor(e.Code, passwordField))
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        throw new RequestValidationException("Podaci nisu ispravni.", errors);
    }

    private static string FieldFor(string code, string passwordField) => code switch
    {
        "PasswordMismatch" => "currentPassword",          // pogresna trenutna lozinka
        _ when code.StartsWith("Password") => passwordField,
        _ when code.Contains("Email") => "email",
        _ when code.Contains("UserName") => "userName",
        _ => "general"
    };
}