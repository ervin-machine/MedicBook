namespace MediBook.Model.SearchObjects;

public class ReviewSearchObject : BaseSearchObject
{
    /// <summary>Tab "Recenzije" na profilu doktora: ?doctorId=1&amp;page=1.</summary>
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
    public int? MinRating { get; set; }
}