using System.Security.Claims;
using System.Text;
using MedicBook.API.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace MediBook.API.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddMediBookJwt(this IServiceCollection services, JwtSettings jwt)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = JwtEvents.OnTokenValidated,
                    OnChallenge = JwtEvents.OnChallenge,
                    OnForbidden = JwtEvents.OnForbidden
                };
            });

        return services;
    }

    /// <summary>
    /// Fallback policy: svaki endpoint BEZ [Authorize] ili [AllowAnonymous] trazi prijavljenog korisnika.
    /// Zaboravljen atribut tako znaci "zakljucano", a ne "otvoreno svima".
    /// </summary>
    public static IServiceCollection AddMediBookAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }
}