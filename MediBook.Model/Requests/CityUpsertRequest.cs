using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

public class CityUpsertRequest
{
    [Required(ErrorMessage = "Naziv je obavezan.")]
    [MaxLength(100, ErrorMessage = "Naziv može imati najviše 100 znakova.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Država je obavezna.")]
    public int? CountryId { get; set; }
}