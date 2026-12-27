using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>
/// Isti request za dodavanje i izmjenu drzave (upsert).
/// Atributi se automatski provjeravaju; neispravan zahtjev vraca 400 s porukom po polju.
/// </summary>
public class CountryUpsertRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(100, ErrorMessage = "Naziv može imati najviše 100 znakova.")]
    public string Name { get; set; } = string.Empty;
}
