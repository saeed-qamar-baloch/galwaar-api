using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.DTOs.Poet;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/poets")]
public class AdminPoetsController : BaseApiController
{
    private readonly IPoetService _poetService;
    private readonly IAdminService _adminService;

    public AdminPoetsController(IPoetService poetService, IAdminService adminService)
    {
        _poetService = poetService;
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPoets([FromQuery] PoetFilterParams filter)
    {
        var result = await _poetService.GetPoetsAsync(filter);
        return OkResponse(result);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var result = await _poetService.GetPoetBySlugAsync(slug);
        return OkResponse(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePoetDto dto)
    {
        var result = await _poetService.CreatePoetAsync(dto);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Create, "Poet",
            result.Id.ToString(), $"Created: {result.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse(result, "Poet created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePoetDto dto)
    {
        var result = await _poetService.UpdatePoetAsync(id, dto);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Update, "Poet",
            id.ToString(), $"Updated: {result.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse(result, "Poet updated.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _poetService.DeletePoetAsync(id);
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Delete, "Poet",
            id.ToString(), null, HttpContext.Connection.RemoteIpAddress?.ToString());
        return OkResponse<object?>(null, "Poet deleted.");
    }
}
