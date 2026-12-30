using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MedicBook.Model.Exceptions;
using MedicBook.Services.Auth;

namespace MediBook.API.Auth;

/// <summary>Implementacija u API-ju, jer samo API zna za HttpContext i claimove.</summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public int? UserId => GetInt(ClaimTypes.NameIdentifier);
    public int? PatientId => GetInt(CustomClaimTypes.PatientId);
    public int? DoctorId => GetInt(CustomClaimTypes.DoctorId);
    public string? TokenId => Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);

    public DateTime? TokenExpiresAt =>
        long.TryParse(Principal?.FindFirstValue(JwtRegisteredClaimNames.Exp), out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
            : null;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    public int RequireUserId() => UserId ?? throw new UnauthorizedException("Niste prijavljeni.");

    private int? GetInt(string claimType) =>
        int.TryParse(Principal?.FindFirstValue(claimType), out var value) ? value : null;
}