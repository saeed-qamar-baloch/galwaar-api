using RekhtaBalochi.DTOs.Poet;

namespace RekhtaBalochi.Services.Interfaces;

// ── Per-hit DTOs ──────────────────────────────────────────────────────────────

/// <summary>A single poem/content hit returned by the search engine.</summary>
public class SearchContentHit
{
    public int    Id           { get; set; }
    public string Title        { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string Slug         { get; set; } = string.Empty;
    public string? FeaturedImage { get; set; }
    public string ContentType  { get; set; } = string.Empty;
    public int    LikeCount    { get; set; }
    public int    ViewCount    { get; set; }
    public string PoetName     { get; set; } = string.Empty;
    public string PoetSlug     { get; set; } = string.Empty;
    public string? PoetPicture { get; set; }
    /// <summary>Snippet from the poem body/transliteration showing context around the match.</summary>
    public string? Excerpt     { get; set; }
    /// <summary>Which field(s) produced this hit, e.g. "title", "body", "poetName".</summary>
    public string  MatchedField { get; set; } = "title";
    /// <summary>Relevance score (higher = better match). Purely informational.</summary>
    public double  Score        { get; set; }
}

/// <summary>A single poet hit returned by the search engine.</summary>
public class SearchPoetHit
{
    public int     Id             { get; set; }
    public string  Name           { get; set; } = string.Empty;
    public string? NameInBalochi  { get; set; }
    public string  Slug           { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public string? Era            { get; set; }
    public bool    IsVerified     { get; set; }
    public int     ContentCount   { get; set; }
    public int     FollowerCount  { get; set; }
    public string  MatchedField   { get; set; } = "name";
    public double  Score          { get; set; }
}

/// <summary>A single book hit returned by the search engine.</summary>
public class SearchBookHit
{
    public int     Id           { get; set; }
    public string  Title        { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string  Slug         { get; set; } = string.Empty;
    public string? CoverImage   { get; set; }
    public int?    PublishedYear { get; set; }
    public string? Publisher    { get; set; }
    public string  PoetName     { get; set; } = string.Empty;
    public string  PoetSlug     { get; set; } = string.Empty;
    public double  Score        { get; set; }
}

// ── Top-level result envelope ─────────────────────────────────────────────────

public class SearchResultDto
{
    public string  Query          { get; set; } = string.Empty;
    public int     TotalResults   { get; set; }
    /// <summary>How long the search took, in milliseconds.</summary>
    public int     TookMs         { get; set; }
    /// <summary>
    /// Best alternative query to try when the original query yields few results.
    /// Populated only when TotalResults &lt; 3.
    /// </summary>
    public string? SuggestedQuery { get; set; }

    public IEnumerable<SearchContentHit> Contents { get; set; } = [];
    public IEnumerable<SearchPoetHit>    Poets    { get; set; } = [];
    public IEnumerable<SearchBookHit>    Books    { get; set; } = [];
}

// ── Service contract ──────────────────────────────────────────────────────────

public interface ISearchService
{
    /// <summary>
    /// Full-text search with multi-token matching and fuzzy tolerance.
    /// Searches poems, poets, and books. Returns results ranked by relevance score.
    /// </summary>
    Task<SearchResultDto> SearchAsync(string query, int page = 1, int pageSize = 20);
}
