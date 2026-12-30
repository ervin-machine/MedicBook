namespace MediBook.Model.Responses;

public class ReviewResponse
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public int PatientId { get; set; }

    /// <summary>Skraceno ("Amina S."): recenzije su javne, a puno ime pacijenta nije.</summary>
    public string PatientDisplayName { get; set; } = string.Empty;

    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}