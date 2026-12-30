using MedicBook.API.Auth;
using MedicBook.Model.Requests.Auth;
using MedicBook.Model.Responses;
using MedicBook.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthService authService, ITokenService tokenService, ICurrentUser currentUser)
    {
        _authService = authService;
        _tokenService = tokenService;
        _currentUser = currentUser;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var user = await _authService.RegisterPatientAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, BuildResponse(user));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var user = await _authService.LoginAsync(request, ct);
        return Ok(BuildResponse(user));
    }

    /// <summary>Opoziva token s kojim je poslan zahtjev. Nakon ovoga isti token vraca 401.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _authService.LogoutAsync(
            _currentUser.RequireUserId(),
            _currentUser.TokenId!,
            _currentUser.TokenExpiresAt ?? DateTime.UtcNow.AddDays(1),
            ct);

        return NoContent();
    }

    /// <summary>Mijenja lozinku i vraca NOVI token; svi stari tokeni tog korisnika prestaju vaziti.</summary>
    [HttpPost("change-password")]
    public async Task<ActionResult<AuthResponse>> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await _authService.ChangePasswordAsync(_currentUser.RequireUserId(), request, ct);
        return Ok(BuildResponse(user));
    }

    private AuthResponse BuildResponse(AuthUserInfo user)
    {
        var (token, expiresAt) = _tokenService.CreateToken(user);
        return new AuthResponse
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            UserId = user.UserId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = user.Roles,
            PatientId = user.PatientId,
            DoctorId = user.DoctorId
        };
    }
}