using MedicBook.Model.Enums;

namespace MediBook.Services.Database.Entities;

public class Notification : IEntity
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    /// <summary>Termin na koji se notifikacija odnosi; klik na nju otvara detalje termina.</summary>
    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}