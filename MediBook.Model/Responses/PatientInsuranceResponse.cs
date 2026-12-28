namespace MediBook.Model.Responses;

public class PatientInsuranceResponse
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string InsuranceProvider { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public DateOnly? ValidFrom { get; set; }
    public DateOnly ValidUntil { get; set; }

    /// <summary>Vazi li polica danas; mobilna je prikazuje zelenom ili crvenom oznakom.</summary>
    public bool IsValid => ValidUntil >= DateOnly.FromDateTime(DateTime.Today)
                           && (ValidFrom is null || ValidFrom <= DateOnly.FromDateTime(DateTime.Today));
}