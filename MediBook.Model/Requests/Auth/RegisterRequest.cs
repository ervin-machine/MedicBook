using System.ComponentModel.DataAnnotations;

namespace MediBook.Model.Requests.Auth;

/// <summary>Registracija je samo za pacijente; doktore dodaje admin (T-040).</summary>
public class RegisterRequest
{
    [Required(ErrorMessage = "Ime je obavezno.")]
    [MaxLength(50, ErrorMessage = "Ime može imati najviše 50 znakova.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Prezime je obavezno.")]
    [MaxLength(50, ErrorMessage = "Prezime može imati najviše 50 znakova.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Korisničko ime je obavezno.")]
    [MinLength(3, ErrorMessage = "Korisničko ime mora imati najmanje 3 znaka.")]
    [MaxLength(50, ErrorMessage = "Korisničko ime može imati najviše 50 znakova.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email je obavezan.")]
    [EmailAddress(ErrorMessage = "Email nije ispravan.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Potvrda lozinke je obavezna.")]
    [Compare(nameof(Password), ErrorMessage = "Lozinke se ne podudaraju.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Broj telefona nije ispravan.")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Datum rođenja je obavezan.")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Grad je obavezan.")]
    public int? CityId { get; set; }

    public int? BloodTypeId { get; set; }

    [MaxLength(200, ErrorMessage = "Adresa može imati najviše 200 znakova.")]
    public string? Address { get; set; }
}