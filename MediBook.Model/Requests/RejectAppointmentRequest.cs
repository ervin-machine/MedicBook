using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Doktor ili admin odbija/otkazuje termin. Razlog je obavezan, jer ga pacijent dobija u emailu (T-094).</summary>
public class RejectAppointmentRequest
{
    [Required(ErrorMessage = "Razlog odbijanja je obavezan.")]
    [MaxLength(500, ErrorMessage = "Razlog može imati najviše 500 znakova.")]
    public string Reason { get; set; } = string.Empty;
}