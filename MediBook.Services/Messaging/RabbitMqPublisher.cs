using System.Text.Json;
using MedicBook.Contracts.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace MediBook.Services.Messaging;

public interface IMessagePublisher
{
    /// <summary>Objavi poruku. Vraca false ako RabbitMQ nije dostupan; nikad ne baca gresku.</summary>
    Task<bool> PublishAsync<T>(string queue, T message, CancellationToken ct = default);
}


/// <summary>
/// Singleton: jedna konekcija i jedan kanal za cijeli API. Konekcija se otvara tek pri prvoj
/// poruci i ponovo ako pukne; semafor osigurava da kanal koristi jedan zahtjev u isto vrijeme.
/// </summary>
public sealed class RabbitMqPublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqPublisher(ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;
    }

    public async Task<bool> PublishAsync<T>(string queue, T message, CancellationToken ct = default)
    {
        var messageType = typeof(T).Name;
        try 
        {
            await _lock.WaitAsync(ct);
            try
            {
                var channel = await GetChannelAsync(ct);
                var properties = new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json",
                    MessageId = Guid.NewGuid().ToString(),
                    Type = messageType
                };

                await channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: queue,
                    mandatory: false,
                    basicProperties: properties,
                    body: JsonSerializer.SerializeToUtf8Bytes(message),
                    cancellationToken: ct);
            }
            finally
            {
                _lock.Release();
            }

            _logger.LogInformation("Objavljena poruka {MessageType} u {Queue}", messageType, queue);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // AC T-090: pad RabbitMQ-a ne rusi zahtjev korisnika; greska ide samo u log.
            _logger.LogError(ex, "Objava poruke {MessageType} u {Queue} nije uspjela", messageType, queue);
            return false;
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        if (_connection is not { IsOpen: true })
        {
            _connection = await RabbitMqSetup.CreateFactory().CreateConnectionAsync(ct);
        }

        _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
        await RabbitMqSetup.DeclareTopologyAsync(_channel, ct);
        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.CloseAsync();
        if (_connection is not null) await _connection.CloseAsync();
    }
}