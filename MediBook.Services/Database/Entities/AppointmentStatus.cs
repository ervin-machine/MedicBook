namespace MediBook.Services.Database.Entities;

public class AppointmentStatus : IEntity
{
    public int Id { get; set; }

    /// <summary>Sistemski kod (Pending, Confirmed...). Ne mijenja se.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Naziv za prikaz (Na cekanju, Potvrden...). Admin ga smije mijenjati.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Boja statusa u UI-ju, npr. "#F59E0B".</summary>
    public string ColorHex { get; set; } = "#9E9E9E";
}