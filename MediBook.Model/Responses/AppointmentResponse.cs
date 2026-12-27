namespace MediBook.Model.Responses;

/// <summary>Stavka liste termina (desktop T-126, mobilna "Moji pregledi" T-147).</summary>
public class AppointmentResponse
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Reason { get; set; } = string.Empty;

    public int StatusId { get; set; }
    /// <summary>Pending, Confirmed, Cancelled, Completed: klijent odlucuje logiku po ovome.</summary>
    public string StatusCode { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public string StatusColorHex { get; set; } = string.Empty;

    public decimal Price { get; set; }
    public bool IsPaid { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool HasReview { get; set; }
    public bool HasMedicalRecord { get; set; }
}