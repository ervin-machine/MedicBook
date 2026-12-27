namespace MediBook.Contracts.Messaging;

/// <summary>
/// Nazivi RabbitMQ queue-ova. API objavljuje, Worker slusa.
/// Ugovori poruka (record klase) dodaju se u ovaj folder u epicu E9 (T-090).
/// </summary>
public static class QueueNames
{
    public const string AppointmentCreated = "medibook.appointment.created";
    public const string AppointmentRejected = "medibook.appointment.rejected";
    public const string AppointmentReminder = "medibook.appointment.reminder";
    public const string RefundProcessed = "medibook.payment.refunded";
}
