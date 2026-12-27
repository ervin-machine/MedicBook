using Microsoft.AspNetCore.Identity;

namespace MediBook.Services.Auth;

/// <summary>
/// Identity po defaultu vraca poruke na engleskom ("Passwords must have at least one digit").
/// Ovdje ih prevodimo; Code ostaje isti, pa ga kod i dalje moze prepoznati.
/// </summary>
public class BosnianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = $"Email '{email}' je već registrovan." };

    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = $"Korisničko ime '{userName}' je zauzeto." };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = "Email nije ispravan." };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = "Korisničko ime smije sadržavati samo slova bez kvačica, brojeve i znakove - . _ @ +" };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"Lozinka mora imati najmanje {length} znakova." };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "Lozinka mora sadržavati barem jednu cifru." };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "Lozinka mora sadržavati barem jedno malo slovo." };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "Lozinka mora sadržavati barem jedno veliko slovo." };

    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = "Trenutna lozinka nije tačna." };

    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = "Došlo je do greške. Pokušajte ponovo." };
}