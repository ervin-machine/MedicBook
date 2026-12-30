using MedicBook.Model.Enums;

namespace MediBook.Model.Responses;

/// <summary>Metapodaci dokumenta. Sam fajl se preuzima preko DownloadUrl.</summary>
public class DocumentResponse
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DocumentTypeId { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public bool IsIdentityDocument { get; set; }

    public int? AppointmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Description { get; set; }

    public DateTime UploadedAt { get; set; }
    public int UploadedByUserId { get; set; }
    public string UploadedByName { get; set; } = string.Empty;

    public DocumentVerificationStatus VerificationStatus { get; set; }
    public string? VerifiedByName { get; set; }
    public DateTime? VerifiedAt { get; set; }

    /// <summary>Trazi JWT (medicinski podaci), za razliku od slike doktora.</summary>
    public string DownloadUrl => $"/api/documents/{Id}/download";
}