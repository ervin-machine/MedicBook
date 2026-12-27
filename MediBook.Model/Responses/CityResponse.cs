namespace MediBook.Model.Responses;

public class CityResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CountryId { get; set; }

    /// <summary>Mapster ga sam popuni iz City.Country.Name (flattening po imenu).</summary>
    public string CountryName { get; set; } = string.Empty;
}