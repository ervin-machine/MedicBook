using MedicBook.Model.Requests.Auth;

namespace MediBook.Services.Auth;

public interface IAuthService
{
    Task<AuthUserInfo> RegisterPatientAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthUserInfo> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task LogoutAsync(int userId, string tokenId, DateTime tokenExpiresAt, CancellationToken ct = default);
    Task<AuthUserInfo> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);
}