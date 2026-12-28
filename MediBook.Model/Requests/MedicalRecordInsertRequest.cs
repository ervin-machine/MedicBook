using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Doktor ne salje svoj Id: dolazi iz tokena.</summary>
public class MedicalRecordInsertRequest
{
    [Required(ErrorMessage = "Pacijent je obavezan.")]
    public int? PatientId { get; set; }

    /// <summary>Pregled na kojem je nalaz nastao. Bez njega: naknadno unesen nalaz.</summary>
    public int? AppointmentId { get; set; }

    [Required(ErrorMessage = "Dijagnoza je obavezna.")]
    [MaxLength(500, ErrorMessage = "Dijagnoza može imati najviše 500 znakova.")]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(4000, ErrorMessage = "Nalaz može imati najviše 4000 znakova.")]
    public string? Findings { get; set; }

    [MaxLength(2000, ErrorMessage = "Terapija može imati najviše 2000 znakova.")]
    public string? Therapy { get; set; }
}