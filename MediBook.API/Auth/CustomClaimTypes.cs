namespace MediBook.API.Auth;

/// <summary>Nasi claimovi u JWT-u, pored standardnih (NameIdentifier, Role, Jti).</summary>
public static class CustomClaimTypes
{
    public const string PatientId = "patient_id";
    public const string DoctorId = "doctor_id";

    /// <summary>Identity SecurityStamp u trenutku izdavanja; dio 2 ga koristi za ponistavanje starih tokena.</summary>
    public const string SecurityStamp = "sstamp";
}