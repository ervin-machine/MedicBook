using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MedicBook.Model.Responses;
using MedicBook.Services.Database;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace MediBook.API.Auth;

/// <summary>Kuke u JwtBearer middleware: dodatne provjere tokena i odgovori u nasem formatu.</summary>
public static class JwtEvents
{
    /// <summary>
    /// Poziva se kad token prode potpis i rok. Ovdje provjeravamo ono sto JWT sam ne moze znati:
    /// da li je odjavljen i da li je lozinka u medjuvremenu promijenjena.
    /// </summary>
    public static async Task OnTokenValidated(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var jti = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var stamp = principal.FindFirstValue(CustomClaimTypes.SecurityStamp);

        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || jti is null)
        {
            context.Fail("Token nema potrebne podatke.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<MediBookDbContext>();
        var ct = context.HttpContext.RequestAborted;

        if (await db.RevokedTokens.AnyAsync(t => t.Jti == jti, ct))
        {
            context.Fail("Token je opozvan (odjava).");
            return;
        }

        var user = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => new { u.SecurityStamp, u.IsActive })
            .FirstOrDefaultAsync(ct);

        // Promjena lozinke mijenja SecurityStamp, pa svi tokeni izdati prije toga ovdje padaju (T-024).
        if (user is null || !user.IsActive || user.SecurityStamp != stamp)
        {
            context.Fail("Sesija više nije važeća.");
        }
    }

    /// <summary>401: nema tokena, istekao je ili ga je OnTokenValidated odbio.</summary>
    public static async Task OnChallenge(JwtBearerChallengeContext context)
    {
        // Sprijeci default odgovor (prazno tijelo) i posalji nas ErrorResponse.
        context.HandleResponse();

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new ErrorResponse
        {
            Message = context.AuthenticateFailure is null
                ? "Niste prijavljeni."
                : "Sesija je istekla ili nije važeća. Prijavite se ponovo.",
            TraceId = context.HttpContext.TraceIdentifier
        });
    }

    /// <summary>403: korisnik je prijavljen, ali nema potrebnu ulogu.</summary>
    public static async Task OnForbidden(ForbiddenContext context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ErrorResponse
        {
            Message = "Nemate pravo na ovu akciju.",
            TraceId = context.HttpContext.TraceIdentifier
        });
    }
}