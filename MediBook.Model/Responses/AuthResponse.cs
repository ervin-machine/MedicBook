namespace MediBook.Model.Responses;

public class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>UTC. Klijent po ovome zna kad mora ponovo na login.</summary>
    public DateTime ExpiresAt { get; init; }

    public int UserId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];

    /// <summary>Popunjeno samo za pacijenta; mobilna ga koristi za "moje" upite.</summary>
    public int? PatientId { get; init; }

    /// <summary>Popunjeno samo za doktora; desktop po njemu filtrira "moje termine".</summary>
    public int? DoctorId { get; init; }
}