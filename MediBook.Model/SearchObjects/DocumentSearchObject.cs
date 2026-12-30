using MedicBook.Model.Enums;

namespace MediBook.Model.SearchObjects;

public class DocumentSearchObject : BaseSearchObject
{
    public int? PatientId { get; set; }
    public int? DocumentTypeId { get; set; }

    /// <summary>Admin: ?verificationStatus=Pending je lista za verifikaciju (T-134).</summary>
    public DocumentVerificationStatus? VerificationStatus { get; set; }

    /// <summary>Mobilna: true za prikaz statusa licne karte u profilu (T-157).</summary>
    public bool? IsIdentityDocument { get; set; }
}