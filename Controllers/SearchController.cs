using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class SearchController : BaseApiController
{
    private readonly ISearchService _searchService;

    public SearchController(ISearchService searchService) => _searchService = searchService;

    /// <summary>
    /// Full-text search across poems, poets, and books with fuzzy tolerance.
    /// Supports multi-word queries; typos within edit distance 2 are recognised.
    /// </summary>
    /// <param name="q">Search query (required).</param>
    /// <param name="type">Optional filter: "poem" | "poet" | "book". Omit for all types.</param>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Results per page, max 50 (default 20).</param>
    [HttpGet]
    [EnableRateLimiting("Search")]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] string? type     = null,
        [FromQuery] int    page      = 1,
        [FromQuery] int    pageSize  = 20)
    {
        if (string.IsNullOrWhiteSpace(q))
            return FailResponse("Search query cannot be empty.");

        pageSize = Math.Clamp(pageSize, 1, 50);
        page     = Math.Max(1, page);

        var result = await _searchService.SearchAsync(q.Trim(), page, pageSize);

        // Apply type filter server-side so callers can narrow results without a second request
        if (!string.IsNullOrWhiteSpace(type))
        {
            var t = type.ToLower();
            if (t is "poem" or "content") { result.Books = []; result.Poets   = []; }
            else if (t == "poet")         { result.Contents = []; result.Books = []; }
            else if (t == "book")         { result.Contents = []; result.Poets = []; }
        }

        return OkResponse(result);
    }
}
