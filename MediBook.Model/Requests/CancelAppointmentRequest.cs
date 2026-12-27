using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Pacijent otkazuje svoj termin (swipe-to-cancel, T-147). Razlog nije obavezan.</summary>
public class CancelAppointmentRequest
{
    [MaxLength(500, ErrorMessage = "Razlog može imati najviše 500 znakova.")]
    public string? Reason { get; set; }
}