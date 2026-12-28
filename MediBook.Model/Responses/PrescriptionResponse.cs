namespace MediBook.Model.Responses;

public class PrescriptionResponse
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public int? MedicalRecordId { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? Note { get; set; }

    public List<PrescriptionItemResponse> Items { get; set; } = [];
}

public class PrescriptionItemResponse
{
    public int Id { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string? Instructions { get; set; }
}