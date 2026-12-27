namespace MediBook.Contracts.Configuration;

/// <summary>
/// Jedno mjesto za citanje konfiguracije iz .env / environment varijabli.
/// Koriste ga i API i Worker, pa su nazivi kljuceva isti u cijelom sistemu.
/// </summary>
public static class EnvSettings
{
    public static readonly string[] DatabaseKeys = ["DB_SERVER", "DB_NAME", "DB_USER", "SA_PASSWORD"];
    public static readonly string[] JwtKeys = ["JWT_KEY", "JWT_ISSUER", "JWT_AUDIENCE", "JWT_EXPIRES_MINUTES"];
    public static readonly string[] RabbitMqKeys = ["RABBITMQ_HOST", "RABBITMQ_PORT", "RABBITMQ_USER", "RABBITMQ_PASSWORD"];
    public static readonly string[] StripeKeys = ["STRIPE_SECRET_KEY", "STRIPE_PUBLISHABLE_KEY", "STRIPE_WEBHOOK_SECRET"];
    public static readonly string[] SmtpKeys = ["SMTP_HOST", "SMTP_PORT", "SMTP_USER", "SMTP_PASSWORD", "SMTP_FROM"];

    /// <summary>
    /// Ucitava najblizu .env datoteku (trazi od trenutnog foldera prema gore).
    /// NoClobber: varijable koje je vec postavio Docker imaju prednost nad .env.
    /// U kontejneru .env ne postoji (vidi .dockerignore), pa se koristi samo ono sto posalje Compose.
    /// </summary>
    public static void Load()
    {
        DotNetEnv.Env.NoClobber().TraversePath().Load();
    }

    /// <summary>
    /// Provjerava da su sve navedene varijable postavljene. Ako neka nedostaje,
    /// ispisuje jasnu poruku i gasi proces (exit code 1) prije nego sto se bilo sta pokrene.
    /// </summary>
    public static void EnsureRequired(params string[][] keyGroups)
    {
        var missing = keyGroups
            .SelectMany(g => g)
            .Distinct()
            .Where(k => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(k)))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        Console.Error.WriteLine(
            $"[KONFIGURACIJA] Nedostaju obavezne varijable okruzenja: {string.Join(", ", missing)}. " +
            "Provjeri .env datoteku (primjer je u .env.example).");
        Environment.Exit(1);
    }

    public static string Get(string key)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Varijabla okruzenja '{key}' nije postavljena.");
        }
        return value;
    }

    public static int GetInt(string key)
    {
        var raw = Get(key);
        return int.TryParse(raw, out var value)
            ? value
            : throw new InvalidOperationException($"Varijabla okruzenja '{key}' mora biti cijeli broj, a ima vrijednost '{raw}'.");
    }

    public static string SqlConnectionString() =>
        $"Server={Get("DB_SERVER")};Database={Get("DB_NAME")};User Id={Get("DB_USER")};" +
        $"Password={Get("SA_PASSWORD")};TrustServerCertificate=True;MultipleActiveResultSets=True";
}
