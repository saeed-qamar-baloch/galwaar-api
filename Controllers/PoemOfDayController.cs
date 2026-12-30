using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

/// <summary>Public endpoints for the Poem of the Day feature.</summary>
public class PoemOfDayController : BaseApiController
{
    private readonly IPoemOfDayService _service;

    public PoemOfDayController(IPoemOfDayService service) => _service = service;

    /// <summary>Get today's poem of the day. Returns 204 if none is scheduled.</summary>
    [HttpGet]
    public async Task<IActionResult> GetToday()
    {
        var poem = await _service.GetTodayAsync();
        return poem is null ? NoContent() : OkResponse(poem);
    }

    /// <summary>Get the poem of the day for a specific date (yyyy-MM-dd).</summary>
    [HttpGet("{date:datetime}")]
    public async Task<IActionResult> GetByDate(DateTime date)
    {
        var poem = await _service.GetByDateAsync(date);
        return poem is null ? NoContent() : OkResponse(poem);
    }
}
