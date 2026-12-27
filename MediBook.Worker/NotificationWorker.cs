using MediBook.Contracts.Configuration;

namespace MediBook.Worker;

/// <summary>
/// Kostur Worker servisa. U fazi E0 samo dokazuje da kontejner starta, cita konfiguraciju
/// i radi dok se ne ugasi. RabbitMQ consumer (AsyncEventingBasicConsumer) i slanje emailova
/// dodaju se u epicu E9 (T-091 do T-094).
/// </summary>
public class NotificationWorker : BackgroundService
{
    private readonly ILogger<NotificationWorker> _logger;

    public NotificationWorker(ILogger<NotificationWorker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "MediBook.Worker pokrenut. RabbitMQ {Host}:{Port}, SMTP {SmtpHost}",
            EnvSettings.Get("RABBITMQ_HOST"), EnvSettings.Get("RABBITMQ_PORT"), EnvSettings.Get("SMTP_HOST"));

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("MediBook.Worker se gasi");
        }
    }
}
