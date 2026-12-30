using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.Content;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class ContentsController : BaseApiController
{
    private readonly IContentService _contentService;

    public ContentsController(IContentService contentService) => _contentService = contentService;

    /// <summary>Get paginated list of published content with filters.</summary>
    [HttpGet]
    public async Task<IActionResult> GetContents([FromQuery] ContentFilterParams filter)
    {
        var result = await _contentService.GetContentsAsync(filter, CurrentUserId);
        return OkResponse(result);
    }

    /// <summary>Get featured content.</summary>
    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured([FromQuery] int count = 10)
    {
        var result = await _contentService.GetFeaturedContentsAsync(count);
        return OkResponse(result);
    }

    /// <summary>Get trending content (sorted by views).</summary>
    [HttpGet("trending")]
    public async Task<IActionResult> GetTrending([FromQuery] int count = 10)
    {
        var result = await _contentService.GetTrendingContentsAsync(count);
        return OkResponse(result);
    }

    /// <summary>Get content detail by slug.</summary>
    [HttpGet("{slug}", Name = "GetContentBySlug")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var result = await _contentService.GetContentBySlugAsync(slug, CurrentUserId);
        await _contentService.IncrementViewCountAsync(result.Id);
        return OkResponse(result);
    }

    /// <summary>Like or unlike a content. Returns true if now liked.</summary>
    [HttpPost("{id:int}/like")]
    [Authorize]
    public async Task<IActionResult> ToggleLike(int id)
    {
        var liked = await _contentService.ToggleLikeAsync(id, CurrentUserId!);
        return OkResponse(liked, liked ? "Liked." : "Unliked.");
    }

    /// <summary>Add or remove from favorites. Returns true if now favorited.</summary>
    [HttpPost("{id:int}/favorite")]
    [Authorize]
    public async Task<IActionResult> ToggleFavorite(int id)
    {
        var favorited = await _contentService.ToggleFavoriteAsync(id, CurrentUserId!);
        return OkResponse(favorited, favorited ? "Added to favorites." : "Removed from favorites.");
    }

    /// <summary>Add or remove from bookmarks. Returns true if now bookmarked.</summary>
    [HttpPost("{id:int}/bookmark")]
    [Authorize]
    public async Task<IActionResult> ToggleBookmark(int id)
    {
        var bookmarked = await _contentService.ToggleBookmarkAsync(id, CurrentUserId!);
        return OkResponse(bookmarked, bookmarked ? "Bookmarked." : "Removed from bookmarks.");
    }

    /// <summary>Get current user's favorites.</summary>
    [HttpGet("favorites")]
    [Authorize]
    public async Task<IActionResult> GetFavorites([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _contentService.GetUserFavoritesAsync(CurrentUserId!, page, pageSize);
        return OkResponse(result);
    }

    /// <summary>Get current user's bookmarks.</summary>
    [HttpGet("bookmarks")]
    [Authorize]
    public async Task<IActionResult> GetBookmarks([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _contentService.GetUserBookmarksAsync(CurrentUserId!, page, pageSize);
        return OkResponse(result);
    }

    /// <summary>Get related content for a given content ID.</summary>
    [HttpGet("{id:int}/related")]
    public async Task<IActionResult> GetRelated(int id, [FromQuery] int count = 6)
    {
        var result = await _contentService.GetRelatedContentsAsync(id, Math.Clamp(count, 1, 12));
        return OkResponse(result);
    }
}
