using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>Pacijent i doktor se ne salju: izvode se iz termina i tokena.</summary>
public class ReviewInsertRequest
{
    [Required(ErrorMessage = "Termin je obavezan.")]
    public int? AppointmentId { get; set; }

    [Required(ErrorMessage = "Ocjena je obavezna.")]
    [Range(1, 5, ErrorMessage = "Ocjena mora biti od 1 do 5.")]
    public int? Rating { get; set; }

    [MaxLength(1000, ErrorMessage = "Komentar može imati najviše 1000 znakova.")]
    public string? Comment { get; set; }
}