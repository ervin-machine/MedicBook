namespace MediBook.Model.SearchObjects;

public class CitySearchObject : BaseSearchObject
{
    /// <summary>Samo gradovi ove drzave (kaskadni dropdown: drzava -> grad).</summary>
    public int? CountryId { get; set; }
}