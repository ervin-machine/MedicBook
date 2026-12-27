using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests;

/// <summary>
/// Kao insert, ali bez korisnickog imena (ne mijenja se) i bez obavezne lozinke.
/// NewPassword se salje samo kad je na desktop formi oznacen checkbox "Promijeni lozinku" (T-123).
/// </summary>
public class DoctorUpdateRequest
{
    [Required(ErrorMessage = "Ime je obavezno.")]
    [MaxLength(50, ErrorMessage = "Ime može imati najviše 50 znakova.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Prezime je obavezno.")]
    [MaxLength(50, ErrorMessage = "Prezime može imati najviše 50 znakova.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email je obavezan.")]
    [EmailAddress(ErrorMessage = "Email nije ispravan.")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Broj telefona nije ispravan.")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Specijalizacija je obavezna.")]
    public int? SpecializationId { get; set; }

    [Required(ErrorMessage = "Grad je obavezan.")]
    public int? CityId { get; set; }

    [MaxLength(200, ErrorMessage = "Adresa može imati najviše 200 znakova.")]
    public string? OfficeAddress { get; set; }

    [MaxLength(2000, ErrorMessage = "Biografija može imati najviše 2000 znakova.")]
    public string? Biography { get; set; }

    [Required(ErrorMessage = "Cijena pregleda je obavezna.")]
    [Range(0, 10000, ErrorMessage = "Cijena mora biti između 0 i 10000 KM.")]
    public decimal? ConsultationPrice { get; set; }

    /// <summary>Null ili prazno: lozinka se ne mijenja.</summary>
    public string? NewPassword { get; set; }
}