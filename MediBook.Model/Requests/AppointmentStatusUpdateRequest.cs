using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Namjerno nema Code: sistemski kod se ne mijenja.</summary>
public class AppointmentStatusUpdateRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(50, ErrorMessage = "Naziv može imati najviše 50 znakova.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Boja je obavezna.")]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Boja mora biti u obliku #RRGGBB, npr. #3B82F6.")]
    public string ColorHex { get; set; } = string.Empty;
}