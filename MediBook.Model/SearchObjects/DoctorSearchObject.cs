using MedicBook.Model.Enums;

namespace MediBook.Model.SearchObjects;

/// <summary>Filteri sa desktop liste (T-122) i filter chipova na mobilnoj (T-142).</summary>
public class DoctorSearchObject : BaseSearchObject
{
    public int? SpecializationId { get; set; }
    public int? CityId { get; set; }
    public decimal? MinRating { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public DoctorSortBy SortBy { get; set; } = DoctorSortBy.Name;
}