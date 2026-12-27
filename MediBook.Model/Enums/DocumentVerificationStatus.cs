namespace MediBook.Model.Enums;

/// <summary>Stanje provjere dokumenta identiteta (licna karta / vozacka), pitanje P-11.</summary>
public enum DocumentVerificationStatus
{
    /// <summary>Obican medicinski dokument; verifikacija se ne radi.</summary>
    NotRequired = 0,
    Pending = 1,
    Verified = 2,
    Rejected = 3
}