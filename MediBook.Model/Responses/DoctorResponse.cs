namespace MediBook.Model.Responses;

public class DoctorResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    public int SpecializationId { get; set; }
    public string SpecializationName { get; set; } = string.Empty;
    public int CityId { get; set; }
    public string CityName { get; set; } = string.Empty;

    public string? OfficeAddress { get; set; }
    public string? Biography { get; set; }
    public decimal ConsultationPrice { get; set; }
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }

    public bool HasImage { get; set; }

    // Racunata polja (bez settera): Mapster ih preskace, a JSON ih ipak salje.
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Relativna adresa slike; Flutter dodaje base URL. Null ako doktor nema sliku.</summary>
    public string? ImageUrl => HasImage ? $"/api/doctors/{Id}/image" : null;
}