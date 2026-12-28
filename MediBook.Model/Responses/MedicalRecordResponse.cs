namespace MediBook.Model.Responses;

public class MedicalRecordResponse
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;

    public int? AppointmentId { get; set; }
    public DateTime? AppointmentStartTime { get; set; }

    public string Diagnosis { get; set; } = string.Empty;
    public string? Findings { get; set; }
    public string? Therapy { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public int PrescriptionCount { get; set; }
}