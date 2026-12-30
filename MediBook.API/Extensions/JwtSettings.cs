using MedicBook.Contracts.Configuration;

namespace MediBook.API.Extensions;

/// <summary>
/// JWT podesavanja iz .env. Koristi ih validacija tokena (ovdje)
/// i izdavanje tokena pri loginu (epic E2, T-021).
/// </summary>
public record JwtSettings(string Key, string Issuer, string Audience, int ExpiresMinutes)
{
    private const int MinimumKeyLength = 32;

    public static JwtSettings FromEnvironment()
    {
        var settings = new JwtSettings(
            EnvSettings.Get("JWT_KEY"),
            EnvSettings.Get("JWT_ISSUER"),
            EnvSettings.Get("JWT_AUDIENCE"),
            EnvSettings.GetInt("JWT_EXPIRES_MINUTES"));

        // HMAC-SHA256 trazi kljuc od najmanje 256 bita; kraci kljuc pada tek pri prvom loginu,
        // pa je bolje pasti odmah pri startu s jasnom porukom.
        if (settings.Key.Length < MinimumKeyLength)
        {
            Console.Error.WriteLine($"[KONFIGURACIJA] JWT_KEY mora imati najmanje {MinimumKeyLength} znaka.");
            Environment.Exit(1);
        }

        return settings;
    }
}
