namespace MediBook.Contracts.Messaging;

public static class QueueNames
{
    public const string AppointmentCreated = "medibook.appointment.created";
    public const string AppointmentRejected = "medibook.appointment.rejected";
    public const string AppointmentReminder = "medibook.appointment.reminder";
    public const string RefundProcessed = "medibook.payment.refunded";

    public static readonly string[] All = [AppointmentCreated, AppointmentRejected, AppointmentReminder, RefundProcessed];

    /// <summary>Queue u koji idu poruke koje ni nakon ponavljanja nisu obradjene.</summary>
    public static string DeadLetter(string queue) => queue + ".dead";
}