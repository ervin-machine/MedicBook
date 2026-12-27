namespace MediBook.Services.Database.Entities;

public class PrescriptionItem : IEntity
{
    public int Id { get; set; }

    public int PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;

    public string MedicationName { get; set; } = string.Empty;

    /// <summary>Npr. "500 mg"</summary>
    public string Dosage { get; set; } = string.Empty;

    /// <summary>Npr. "2x dnevno nakon jela, 7 dana"</summary>
    public string? Instructions { get; set; }
}