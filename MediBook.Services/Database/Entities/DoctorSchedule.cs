namespace MediBook.Services.Database.Entities;

/// <summary>
/// Jedan interval radnog vremena, npr. ponedjeljak 08:00–14:00, termini po 30 min.
/// Doktor moze imati vise intervala u istom danu (08–12 i 16–19), ali se ne smiju preklapati.
/// </summary>
public class DoctorSchedule : IEntity
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int SlotDurationMinutes { get; set; }
}