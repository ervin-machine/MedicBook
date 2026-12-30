using System.ComponentModel.DataAnnotations;
using MedicBook.Model.Enums;

namespace MediBook.Model.Requests.Auth;

public class LoginRequest
{
    /// <summary>Korisnicko ime ILI email.</summary>
    [Required(ErrorMessage = "Korisničko ime je obavezno.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aplikacija je obavezna.")]
    public ClientApp? ClientApp { get; set; }
}