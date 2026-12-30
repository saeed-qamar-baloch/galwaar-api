using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.PoemOfDay;

/// <summary>Public response — today's poem of the day.</summary>
public class PoemOfDayDto
{
    public int     Id          { get; set; }
    public string  Date        { get; set; } = string.Empty;   // "YYYY-MM-DD"

    // ── Poem ──────────────────────────────────────────────────────────────────
    public int     ContentId   { get; set; }
    public string  Title       { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string  Slug        { get; set; } = string.Empty;
    public string? FeaturedImage { get; set; }

    // ── Poet ──────────────────────────────────────────────────────────────────
    public string  PoetName    { get; set; } = string.Empty;
    public string? PoetNameInBalochi { get; set; }
    public string  PoetSlug   { get; set; } = string.Empty;
    public string? PoetPicture { get; set; }

    // ── Meta ──────────────────────────────────────────────────────────────────
    public int     ViewCount   { get; set; }
    public int     LikeCount   { get; set; }
}

/// <summary>Admin list view — includes editor note and scheduled status.</summary>
public class PoemOfDayAdminDto : PoemOfDayDto
{
    public string? AdminNote   { get; set; }
    public string? SetByName   { get; set; }
    public bool    IsToday     { get; set; }
    public bool    IsPast      { get; set; }
}

/// <summary>Admin request body for scheduling a poem.</summary>
public class SetPoemOfDayDto
{
    /// <summary>Date to schedule for (ISO 8601, e.g. "2025-12-25").</summary>
    [Required]
    public DateTime Date { get; set; }

    [Required]
    public int ContentId { get; set; }

    [MaxLength(500)]
    public string? AdminNote { get; set; }
}
