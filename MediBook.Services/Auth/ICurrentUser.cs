namespace MediBook.Services.Auth;

/// <summary>
/// Trenutno prijavljeni korisnik, procitan iz JWT tokena.
/// Servisi ga koriste za provjeru vlasnistva, bez znanja o HTTP-u ili JWT-u.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    int? UserId { get; }
    int? PatientId { get; }
    int? DoctorId { get; }

    /// <summary>jti tokena; logout ga upisuje u RevokedTokens.</summary>
    string? TokenId { get; }
    DateTime? TokenExpiresAt { get; }

    bool IsInRole(string role);

    /// <summary>Id korisnika ili UnauthorizedException ako niko nije prijavljen.</summary>
    int RequireUserId();
}