namespace MediBook.Model.Responses;

/// <summary>Detalji termina (desktop T-128, mobilna T-148): sve iz liste + adresa i historija statusa.</summary>
public class AppointmentDetailsResponse : AppointmentResponse
{
    public string? DoctorOfficeAddress { get; set; }
    public string DoctorCityName { get; set; } = string.Empty;
    public int? MedicalRecordId { get; set; }

    public List<AppointmentStatusHistoryResponse> History { get; set; } = [];
}

public class AppointmentStatusHistoryResponse
{
    public string? OldStatusName { get; set; }
    public string NewStatusName { get; set; } = string.Empty;
    public string NewStatusColorHex { get; set; } = string.Empty;

    /// <summary>Ime korisnika koji je promijenio status; null ako je promjenu napravio sistem.</summary>
    public string? ChangedByName { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Reason { get; set; }
}