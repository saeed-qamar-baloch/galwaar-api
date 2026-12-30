using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/dashboard")]
public class AdminDashboardController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminDashboardController(IAdminService adminService) => _adminService = adminService;

    /// <summary>Get dashboard statistics and recent activity.</summary>
    [HttpGet]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _adminService.GetDashboardStatsAsync();
        return OkResponse(stats);
    }
}
