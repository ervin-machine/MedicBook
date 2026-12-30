using MedicBook.Model.Enums;

namespace MediBook.Services.Database.Entities;

/// <summary>Metapodaci dokumenta. Sam fajl je u DocumentContent (vidi objasnjenje).</summary>
public class Document : IEntity
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int DocumentTypeId { get; set; }
    public DocumentType DocumentType { get; set; } = null!;

    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public int UploadedByUserId { get; set; }
    public ApplicationUser UploadedByUser { get; set; } = null!;

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Description { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // Verifikacija (samo za dokumente identiteta)
    public DocumentVerificationStatus VerificationStatus { get; set; } = DocumentVerificationStatus.NotRequired;
    public int? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedByUser { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public DocumentContent Content { get; set; } = null!;
}