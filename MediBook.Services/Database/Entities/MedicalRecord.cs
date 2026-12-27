namespace MediBook.Services.Database.Entities;

public class MedicalRecord : IEntity
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    /// <summary>Pregled na kojem je zapis nastao. Null za zapis unesen naknadno (npr. stari nalaz).</summary>
    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public string Diagnosis { get; set; } = string.Empty;
    public string? Findings { get; set; }
    public string? Therapy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}