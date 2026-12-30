using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.Auth;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    /// <summary>Register a new user account.</summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(dto);
        return OkResponse(result, "Registration successful.");
    }

    /// <summary>Login with email/username and password.</summary>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);
        return OkResponse(result, "Login successful.");
    }

    /// <summary>Refresh access token using a valid refresh token.</summary>
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto dto)
    {
        var result = await _authService.RefreshTokenAsync(dto.RefreshToken);
        return OkResponse(result);
    }

    /// <summary>Logout — revokes the refresh token.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _authService.RevokeTokenAsync(CurrentUserId!);
        return OkResponse<object?>(null, "Logged out successfully.");
    }

    /// <summary>Get the currently authenticated user's profile.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        var profile = await _authService.GetProfileAsync(CurrentUserId!);
        return OkResponse(profile);
    }

    /// <summary>Update the currently authenticated user's profile.</summary>
    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var profile = await _authService.UpdateProfileAsync(CurrentUserId!, dto);
        return OkResponse(profile, "Profile updated.");
    }

    /// <summary>Change password for the currently authenticated user.</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _authService.ChangePasswordAsync(CurrentUserId!, dto);
        return OkResponse<object?>(null, "Password changed successfully.");
    }

    /// <summary>Initiate forgot-password flow (sends reset email).</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _authService.ForgotPasswordAsync(dto);
        return OkResponse<object?>(null, "If that email is registered you will receive a reset link shortly.");
    }

    /// <summary>Complete the password reset using the token from the email.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        await _authService.ResetPasswordAsync(dto);
        return OkResponse<object?>(null, "Password reset successful.");
    }
}
