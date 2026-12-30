using MedicBook.Contracts.Configuration;
using RabbitMQ.Client;

namespace MediBook.Contracts.Messaging;

/// <summary>
/// Konekcija i deklaracija queue-ova na JEDNOM mjestu. API i Worker moraju deklarisati
/// queue-ove s istim argumentima, inace RabbitMQ odbije drugu deklaraciju (PRECONDITION_FAILED).
/// </summary>
public static class RabbitMqSetup
{
    public static ConnectionFactory CreateFactory() => new()
    {
        HostName = EnvSettings.Get("RABBITMQ_HOST"),
        Port = EnvSettings.GetInt("RABBITMQ_PORT"),
        UserName = EnvSettings.Get("RABBITMQ_USER"),
        Password = EnvSettings.Get("RABBITMQ_PASSWORD"),
        ClientProvidedName = AppDomain.CurrentDomain.FriendlyName,
        // Ako RabbitMQ ne radi, zahtjev korisnika ne smije visiti 30 s (default).
        RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
    };

    public static async Task DeclareTopologyAsync(IChannel channel, CancellationToken ct = default)
    {
        foreach (var queue in QueueNames.All)
        {
            var deadLetter = QueueNames.DeadLetter(queue);

            await channel.QueueDeclareAsync(deadLetter, durable: true, exclusive: false, autoDelete: false,
                                            cancellationToken: ct);

            // Odbijena poruka (Nack bez requeue) automatski ide u ".dead" queue.
            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = "",
                    ["x-dead-letter-routing-key"] = deadLetter
                },
                cancellationToken: ct);
        }
    }
}