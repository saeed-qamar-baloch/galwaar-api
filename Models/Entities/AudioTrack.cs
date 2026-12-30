namespace RekhtaBalochi.Models.Entities;

public class AudioTrack
{
    public int    Id               { get; set; }
    public string Title            { get; set; } = string.Empty;
    public string? Description     { get; set; }

    /// <summary>Relative URL served from wwwroot/audio/, e.g. "/audio/2025/06/abc123.mp3".</summary>
    public string  FileUrl         { get; set; } = string.Empty;
    /// <summary>Original filename submitted by the contributor.</summary>
    public string? OriginalFileName { get; set; }
    public int?    DurationSeconds  { get; set; }
    public long?   FileSizeBytes    { get; set; }
    public string? MimeType         { get; set; }
    public int     PlayCount        { get; set; } = 0;

    // ── Contributor ──────────────────────────────────────────────────────────
    /// <summary>FK to the user who submitted this recording.</summary>
    public string? ContributorUserId     { get; set; }
    public virtual ApplicationUser? ContributorUser { get; set; }
    /// <summary>
    /// Display name for the credit line — defaults to contributor's full name but
    /// can be overridden (e.g. "Anonymous" or a pen name).
    /// </summary>
    public string? ContributorDisplayName { get; set; }

    // ── Moderation ───────────────────────────────────────────────────────────
    /// <summary>
    /// False until an admin approves the track. Unapproved tracks are never
    /// visible to the public.
    /// </summary>
    public bool    IsApproved      { get; set; } = false;
    public string? RejectionReason { get; set; }
    public DateTime? ApprovedAt    { get; set; }

    public bool    IsActive        { get; set; } = true;

    // ── Relationships ────────────────────────────────────────────────────────
    public int ContentId { get; set; }
    public virtual Content Content { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
