using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.DTOs.PoemOfDay;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/poem-of-day")]
public class AdminPoemOfDayController : BaseApiController
{
    private readonly IPoemOfDayService _service;

    public AdminPoemOfDayController(IPoemOfDayService service) => _service = service;

    /// <summary>List the schedule for the surrounding 30 days (default).</summary>
    [HttpGet]
    public async Task<IActionResult> GetSchedule([FromQuery] int days = 30)
    {
        var schedule = await _service.GetScheduleAsync(days);
        return OkResponse(schedule);
    }

    /// <summary>
    /// Schedule (or replace) the poem for a given date.
    /// Idempotent — calling twice for the same date overwrites the previous selection.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Set([FromBody] SetPoemOfDayDto dto)
    {
        try
        {
            var result = await _service.SetAsync(dto, CurrentUserId!);
            return OkResponse(result, $"Poem scheduled for {dto.Date:yyyy-MM-dd}.");
        }
        catch (KeyNotFoundException ex) { return FailResponse(ex.Message); }
    }

    /// <summary>Remove a scheduled poem-of-the-day entry by its ID.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return OkResponse<object?>(null, "Schedule entry removed.");
        }
        catch (KeyNotFoundException ex) { return FailResponse(ex.Message); }
    }
}
