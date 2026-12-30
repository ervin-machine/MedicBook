using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Klijent salje SAMO termin. Iznos racuna server iz termina.</summary>
public class CreatePaymentIntentRequest
{
    [Required(ErrorMessage = "Termin je obavezan.")]
    public int? AppointmentId { get; set; }
}