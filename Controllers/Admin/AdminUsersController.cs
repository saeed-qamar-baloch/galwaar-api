using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/users")]
public class AdminUsersController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminUsersController(IAdminService adminService) => _adminService = adminService;

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        var result = await _adminService.GetUsersAsync(page, pageSize, search);
        return OkResponse(result);
    }

    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUser(string userId)
    {
        var user = await _adminService.GetUserByIdAsync(userId);
        return OkResponse(user);
    }

    [HttpPut("{userId}")]
    public async Task<IActionResult> UpdateUser(string userId, [FromBody] AdminUpdateUserDto dto)
    {
        var user = await _adminService.UpdateUserAsync(userId, dto);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Update,
            "User", userId, "User updated", HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse(user, "User updated.");
    }

    [HttpPost("{userId}/ban")]
    public async Task<IActionResult> BanUser(string userId, [FromBody] BanUserDto dto)
    {
        await _adminService.BanUserAsync(userId, dto, CurrentUserId!);
        return OkResponse<object?>(null, "User banned.");
    }

    [HttpPost("{userId}/unban")]
    public async Task<IActionResult> UnbanUser(string userId)
    {
        await _adminService.UnbanUserAsync(userId, CurrentUserId!);
        return OkResponse<object?>(null, "User unbanned.");
    }

    [HttpDelete("{userId}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        await _adminService.DeleteUserAsync(userId, CurrentUserId!);
        return OkResponse<object?>(null, "User deleted.");
    }
}
