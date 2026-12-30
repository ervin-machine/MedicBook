namespace MediBook.Contracts.Messaging;

/// <summary>
/// Sve sto Worker treba za email o terminu. Worker nema pristup bazi,
/// pa poruka mora biti samodovoljna.
/// </summary>
public record AppointmentInfo(
    int AppointmentId,
    string PatientEmail,
    string PatientName,
    string DoctorName,
    string SpecializationName,
    DateTime StartTime,
    string? OfficeAddress,
    string CityName);

/// <summary>Pacijent je zakazao termin.</summary>
public record AppointmentCreatedMessage(AppointmentInfo Appointment);

/// <summary>Doktor ili admin je odbio/otkazao termin.</summary>
public record AppointmentRejectedMessage(AppointmentInfo Appointment, string Reason);

/// <summary>Termin pocinje za manje od 24h.</summary>
public record AppointmentReminderMessage(AppointmentInfo Appointment);

/// <summary>Novac za otkazan termin je vracen.</summary>
public record RefundProcessedMessage(AppointmentInfo Appointment, decimal Amount, string Currency);