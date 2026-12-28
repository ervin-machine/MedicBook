using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class PatientInsuranceInsertRequest
{
    /// <summary>Samo admin ga salje; pacijentu dolazi iz tokena.</summary>
    public int? PatientId { get; set; }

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