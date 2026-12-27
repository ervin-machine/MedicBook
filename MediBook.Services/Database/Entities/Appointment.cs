namespace MediBook.Services.Database.Entities;

public class Appointment : IEntity
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    public int StatusId { get; set; }
    public AppointmentStatus Status { get; set; } = null!;

    /// <summary>Lokalno vrijeme ordinacije (vidi uvod).</summary>
    public DateTime StartTime { get; set; }

    /// <summary>StartTime + trajanje slota iz rasporeda; cuva se zbog provjere preklapanja.</summary>
    public DateTime EndTime { get; set; }

    public string Reason { get; set; } = string.Empty;

    /// <summary>Cijena prepisana od doktora u trenutku rezervacije.</summary>
    public decimal Price { get; set; }

    public bool IsPaid { get; set; }

    /// <summary>Zadnji razlog odbijanja/otkazivanja, za brz prikaz. Puna historija je u StatusHistory.</summary>
    public string? CancellationReason { get; set; }

    /// <summary>Da li je poslan email podsjetnik 24h prije (T-093).</summary>
    public bool ReminderSent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AppointmentStatusHistory> StatusHistory { get; set; } = new List<AppointmentStatusHistory>();
    public MedicalRecord? MedicalRecord { get; set; }

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public Review? Review { get; set; }
}