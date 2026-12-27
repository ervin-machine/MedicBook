namespace MediBook.Model.Enums;

/// <summary>
/// Vrijednosti su jednake Id-evima u tabeli AppointmentStatuses.
/// Nikad ih ne mijenjaj nakon prve migracije.
/// </summary>
public enum AppointmentStatusEnum
{
    Pending = 1,
    Confirmed = 2,
    Cancelled = 3,
    Completed = 4
}