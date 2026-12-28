using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Bez PatientId: polica ne moze "preci" na drugog pacijenta.</summary>
public class PatientInsuranceUpdateRequest
{
    [Required(ErrorMessage = "Osiguravač je obavezan.")]
    [MaxLength(150, ErrorMessage = "Naziv osiguravača može imati najviše 150 znakova.")]
    public string InsuranceProvider { get; set; } = string.Empty;

    [Required(ErrorMessage = "Broj police je obavezan.")]
    [MaxLength(50, ErrorMessage = "Broj police može imati najviše 50 znakova.")]
    public string PolicyNumber { get; set; } = string.Empty;

    public DateOnly? ValidFrom { get; set; }

    [Required(ErrorMessage = "Datum važenja je obavezan.")]
    public DateOnly? ValidUntil { get; set; }
}