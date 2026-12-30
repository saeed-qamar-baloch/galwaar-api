using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.Poet;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class PoetsController : BaseApiController
{
    private readonly IPoetService _poetService;

    public PoetsController(IPoetService poetService) => _poetService = poetService;

    /// <summary>Get paginated list of poets with optional filters.</summary>
    [HttpGet]
    public async Task<IActionResult> GetPoets([FromQuery] PoetFilterParams filter)
    {
        // Inject caller's identity so the service can filter by followed poets
        filter.CurrentUserId = CurrentUserId;
        var result = await _poetService.GetPoetsAsync(filter);
        return OkResponse(result);
    }

    /// <summary>Get featured poets.</summary>
    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured([FromQuery] int count = 10)
    {
        var result = await _poetService.GetFeaturedPoetsAsync(count);
        return OkResponse(result);
    }

    /// <summary>Get a poet by slug with full details.</summary>
    [HttpGet("{slug}", Name = "GetPoetBySlug")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var result = await _poetService.GetPoetBySlugAsync(slug, CurrentUserId);
        await _poetService.IncrementViewCountAsync(result.Id);
        return OkResponse(result);
    }

    /// <summary>Follow a poet. Requires authentication.</summary>
    [HttpPost("{id:int}/follow")]
    [Authorize]
    public async Task<IActionResult> Follow(int id)
    {
        var followed = await _poetService.FollowPoetAsync(id, CurrentUserId!);
        return OkResponse(followed, followed ? "Now following this poet." : "Already following.");
    }

    /// <summary>Unfollow a poet. Requires authentication.</summary>
    [HttpDelete("{id:int}/follow")]
    [Authorize]
    public async Task<IActionResult> Unfollow(int id)
    {
        var unfollowed = await _poetService.UnfollowPoetAsync(id, CurrentUserId!);
        return OkResponse(unfollowed, "Unfollowed.");
    }
}
