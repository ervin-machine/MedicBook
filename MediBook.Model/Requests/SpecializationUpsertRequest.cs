using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class SpecializationUpsertRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(100, ErrorMessage = "Naziv može imati najviše 100 znakova.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Opis može imati najviše 1000 znakova.")]
    public string? Description { get; set; }

    /// <summary>Kljucne rijeci odvojene zarezom; koristi ih recommender (E10).</summary>
    [MaxLength(500, ErrorMessage = "Ključne riječi mogu imati najviše 500 znakova.")]
    public string? Keywords { get; set; }
}