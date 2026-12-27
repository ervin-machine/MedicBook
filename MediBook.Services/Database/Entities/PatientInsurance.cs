namespace MediBook.Services.Database.Entities;

public class PatientInsurance : IEntity
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    /// <summary>Npr. "Zavod zdravstvenog osiguranja KS"</summary>
    public string InsuranceProvider { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;

    public DateOnly? ValidFrom { get; set; }
    public DateOnly ValidUntil { get; set; }
}