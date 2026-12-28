using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Pacijent i termin se ne mijenjaju: zapis ostaje vezan za isti pregled.</summary>
public class MedicalRecordUpdateRequest
{
    [Required(ErrorMessage = "Dijagnoza je obavezna.")]
    [MaxLength(500, ErrorMessage = "Dijagnoza može imati najviše 500 znakova.")]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(4000, ErrorMessage = "Nalaz može imati najviše 4000 znakova.")]
    public string? Findings { get; set; }

    [MaxLength(2000, ErrorMessage = "Terapija može imati najviše 2000 znakova.")]
    public string? Therapy { get; set; }
}