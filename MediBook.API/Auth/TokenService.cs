using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MedicBook.API.Extensions;
using MedicBook.Services.Auth;
using Microsoft.IdentityModel.Tokens;

namespace MediBook.API.Auth;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(AuthUserInfo user);
}

public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;
    private readonly SigningCredentials _credentials;

    public TokenService(JwtSettings settings)
    {
        _settings = settings;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        _credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }

    public (string Token, DateTime ExpiresAt) CreateToken(AuthUserInfo user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiresMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(CustomClaimTypes.SecurityStamp, user.SecurityStamp)
        };

        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (user.PatientId is not null)
        {
            claims.Add(new Claim(CustomClaimTypes.PatientId, user.PatientId.Value.ToString()));
        }
        if (user.DoctorId is not null)
        {
            claims.Add(new Claim(CustomClaimTypes.DoctorId, user.DoctorId.Value.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: _credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}