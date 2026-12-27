namespace MediBook.Services.Database.Entities;

/// <summary>
/// Jedan red = jedna promjena statusa. Redovi se samo dodaju, nikad se ne mijenjaju ni brisu.
/// </summary>
public class AppointmentStatusHistory : IEntity
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    /// <summary>Null kod kreiranja termina (nema prethodnog statusa).</summary>
    public int? OldStatusId { get; set; }
    public AppointmentStatus? OldStatus { get; set; }

    public int NewStatusId { get; set; }
    public AppointmentStatus NewStatus { get; set; } = null!;

    /// <summary>Ko je promijenio. Null ako je promjenu napravio sistem.</summary>
    public int? ChangedByUserId { get; set; }
    public ApplicationUser? ChangedByUser { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }
}