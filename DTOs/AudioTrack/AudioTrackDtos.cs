using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.AudioTrack;

/// <summary>Audio track data returned to the public (approved tracks only).</summary>
public class AudioTrackDto
{
    public int     Id                   { get; set; }
    public string  Title                { get; set; } = string.Empty;
    public string? Description          { get; set; }
    public string  FileUrl              { get; set; } = string.Empty;
    public int?    DurationSeconds      { get; set; }
    public long?   FileSizeBytes        { get; set; }
    public string? MimeType             { get; set; }
    public int     PlayCount            { get; set; }
    public string? ContributorDisplayName { get; set; }
    public string? ContributorUserId    { get; set; }
    public DateTime CreatedAt           { get; set; }
}

/// <summary>Admin view — includes moderation status and contributor info.</summary>
public class AudioTrackAdminDto : AudioTrackDto
{
    public bool    IsApproved         { get; set; }
    public string? RejectionReason    { get; set; }
    public DateTime? ApprovedAt       { get; set; }
    public string? OriginalFileName   { get; set; }
    public int     ContentId          { get; set; }
    public string  ContentTitle       { get; set; } = string.Empty;
    public string  ContentSlug        { get; set; } = string.Empty;
}

/// <summary>Request body for submitting a new audio recitation.</summary>
public class UploadAudioTrackDto
{
    /// <summary>Human-readable title for this recording, e.g. "Recitation by Ali Hassan".</summary>
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// Display name shown in the "Contributed by" credit line.
    /// Defaults to the user's full name if not supplied.
    /// </summary>
    [MaxLength(200)]
    public string? ContributorDisplayName { get; set; }
}

/// <summary>Admin rejection request.</summary>
public class RejectAudioTrackDto
{
    [MaxLength(500)]
    public string? Reason { get; set; }
}
