using System.Text.Json;
using MedicBook.Contracts.Messaging;
using MedicBook.Worker.Email;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace MediBook.Worker;

/// <summary>
/// Slusa sva cetiri queue-a. Za svaku poruku: deserijalizuj, napravi email, posalji.
/// Uspjeh -> ACK. Tri neuspjela pokusaja -> NACK bez requeue -> dead-letter queue (T-091).
/// </summary>
public class NotificationWorker : BackgroundService
{
    private const int MaxAttempts = 3;

    private readonly ILogger<NotificationWorker> _logger;
    private readonly IEmailSender _emailSender;
    private IConnection? _connection;
    private IChannel? _channel;

    public NotificationWorker(ILogger<NotificationWorker> logger, IEmailSender emailSender)
    {
        _logger = logger;
        _emailSender = emailSender;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _connection = await ConnectWithRetryAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await RabbitMqSetup.DeclareTopologyAsync(_channel, stoppingToken);

        // Najvise 5 neobradjenih poruka istovremeno po consumeru.
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 5, global: false, cancellationToken: stoppingToken);

        await SubscribeAsync<AppointmentCreatedMessage>(QueueNames.AppointmentCreated, EmailTemplates.AppointmentCreated, stoppingToken);
        await SubscribeAsync<AppointmentRejectedMessage>(QueueNames.AppointmentRejected, EmailTemplates.AppointmentRejected, stoppingToken);
        await SubscribeAsync<AppointmentReminderMessage>(QueueNames.AppointmentReminder, EmailTemplates.AppointmentReminder, stoppingToken);
        await SubscribeAsync<RefundProcessedMessage>(QueueNames.RefundProcessed, EmailTemplates.RefundProcessed, stoppingToken);

        _logger.LogInformation("MediBook.Worker sluša {Count} queue-a", QueueNames.All.Length);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("MediBook.Worker se gasi");
        }
    }

    private async Task SubscribeAsync<T>(string queue, Func<T, EmailContent> buildEmail, CancellationToken ct)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel!);
        consumer.ReceivedAsync += (_, ea) => HandleAsync(ea, queue, buildEmail, ct);

        // autoAck: false -> poruka ostaje u queue-u dok je MI ne potvrdimo.
        await _channel!.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: ct);
    }

    private async Task HandleAsync<T>(BasicDeliverEventArgs ea, string queue, Func<T, EmailContent> buildEmail, CancellationToken ct)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["Queue"] = queue,
            ["MessageId"] = ea.BasicProperties.MessageId ?? "-"
        });

        EmailContent email;
        try
        {
            var message = JsonSerializer.Deserialize<T>(ea.Body.Span)
                          ?? throw new JsonException("Prazna poruka.");
            email = buildEmail(message);
        }
        catch (JsonException ex)
        {
            // Pokvarena poruka nikad nece uspjeti: bez ponavljanja direktno u dead-letter.
            _logger.LogError(ex, "Neispravna poruka; šaljem je u dead-letter queue");
            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, ct);
            return;
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _emailSender.SendAsync(email, ct);
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
                _logger.LogInformation("Email '{Subject}' poslan na {To}", email.Subject, email.ToEmail);
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && !ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Slanje emaila, pokušaj {Attempt}/{Max} nije uspio; ponavljam", attempt, MaxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email nije poslan nakon {Max} pokušaja; poruka ide u dead-letter queue", MaxAttempts);
                await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, ct);
                return;
            }
        }
    }

    private async Task<IConnection> ConnectWithRetryAsync(CancellationToken ct)
    {
        var factory = RabbitMqSetup.CreateFactory();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await factory.CreateConnectionAsync(ct);
            }
            catch (BrokerUnreachableException) when (attempt < 10)
            {
                _logger.LogWarning("RabbitMQ još nije dostupan (pokušaj {Attempt}/10), čekam 3 s", attempt);
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.CloseAsync();
        if (_connection is not null) await _connection.CloseAsync();
        await base.StopAsync(cancellationToken);
    }
}