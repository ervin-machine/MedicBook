using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class PrescriptionInsertRequest
{
    [Required(ErrorMessage = "Pacijent je obavezan.")]
    public int? PatientId { get; set; }

    /// <summary>Nalaz uz koji se izdaje recept (opciono).</summary>
    public int? MedicalRecordId { get; set; }

    [MaxLength(1000, ErrorMessage = "Napomena može imati najviše 1000 znakova.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Recept mora imati barem jedan lijek.")]
    [MinLength(1, ErrorMessage = "Recept mora imati barem jedan lijek.")]
    public List<PrescriptionItemRequest> Items { get; set; } = [];
}

public class PrescriptionItemRequest
{
    [Required(ErrorMessage = "Naziv lijeka je obavezan.")]
    [MaxLength(200, ErrorMessage = "Naziv lijeka može imati najviše 200 znakova.")]
    public string MedicationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doza je obavezna.")]
    [MaxLength(100, ErrorMessage = "Doza može imati najviše 100 znakova.")]
    public string Dosage { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Uputstvo može imati najviše 500 znakova.")]
    public string? Instructions { get; set; }
}