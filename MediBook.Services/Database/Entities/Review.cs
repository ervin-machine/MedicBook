namespace MediBook.Services.Database.Entities;

public class Review : IEntity
{
    public int Id { get; set; }

    /// <summary>Recenzija je vezana za zavrsen pregled: jedan pregled, najvise jedna recenzija.</summary>
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    /// <summary>1-5</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}