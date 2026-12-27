namespace MediBook.Model.Enums;

/// <summary>Po tipu mobilna bira ikonu i gdje vodi klik na notifikaciju.</summary>
public enum NotificationType
{
    AppointmentCreated = 1,
    AppointmentConfirmed = 2,
    AppointmentRejected = 3,
    AppointmentCancelled = 4,
    AppointmentCompleted = 5,
    AppointmentReminder = 6,
    PaymentSucceeded = 7,
    PaymentRefunded = 8,
    DocumentVerified = 9,
    DocumentRejected = 10
}