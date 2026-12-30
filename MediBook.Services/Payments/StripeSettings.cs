namespace MediBook.Services.Payments;

/// <summary>
/// Stripe kljucevi iz .env. API ih ucita pri startu i registruje kao singleton,
/// pa Services ne zavisi od EnvSettings.
/// </summary>
public record StripeSettings(string SecretKey, string PublishableKey, string WebhookSecret, string Currency = "bam");