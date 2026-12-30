namespace RekhtaBalochi.Models.Entities;

/// <summary>
/// Admin-curated "Poem of the Day" schedule.
/// One row per calendar date.  Admins can pre-schedule poems days in advance.
/// </summary>
public class PoemOfDay
{
    public int Id { get; set; }

    /// <summary>
    /// The date this poem should appear (UTC date, time portion is ignored).
    /// Unique — only one poem allowed per day.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>FK → Content.Id</summary>
    public int ContentId { get; set; }
    public virtual Content Content { get; set; } = null!;

    /// <summary>Optional admin note — e.g. "National Day tribute".</summary>
    public string? AdminNote { get; set; }

    /// <summary>The admin who scheduled this poem.</summary>
    public string? SetByUserId { get; set; }
    public virtual ApplicationUser? SetByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
