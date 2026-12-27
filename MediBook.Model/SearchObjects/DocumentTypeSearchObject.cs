namespace MediBook.Model.SearchObjects;

public class DocumentTypeSearchObject : BaseSearchObject
{
    /// <summary>true: samo tipovi za verifikaciju; false: samo medicinski; null: svi.</summary>
    public bool? IsIdentityDocument { get; set; }
}