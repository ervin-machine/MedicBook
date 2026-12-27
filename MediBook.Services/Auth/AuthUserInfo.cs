namespace MediBook.Services.Auth;

public record AuthUserInfo(
    int UserId,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles,
    int? PatientId,
    int? DoctorId,
    string SecurityStamp);