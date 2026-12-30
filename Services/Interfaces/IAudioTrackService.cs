using RekhtaBalochi.DTOs.AudioTrack;

namespace RekhtaBalochi.Services.Interfaces;

public interface IAudioTrackService
{
    /// <summary>Upload a new audio recitation for a poem. Returns the created track (pending approval).</summary>
    Task<AudioTrackDto> UploadAsync(int contentId, IFormFile file, UploadAudioTrackDto dto, string contributorUserId, string contributorFullName);

    /// <summary>Get all approved audio tracks for a poem (public).</summary>
    Task<IEnumerable<AudioTrackDto>> GetApprovedAsync(int contentId);

    /// <summary>Increment play count for a track.</summary>
    Task IncrementPlayCountAsync(int id);

    /// <summary>Delete a track (owner or admin). Also removes the physical file.</summary>
    Task DeleteAsync(int id, string requestingUserId, bool isAdmin);

    // ── Admin ─────────────────────────────────────────────────────────────────

    /// <summary>List all pending (unapproved) tracks across all poems.</summary>
    Task<IEnumerable<AudioTrackAdminDto>> GetPendingAsync();

    /// <summary>List all tracks (pending + approved) for admin review.</summary>
    Task<IEnumerable<AudioTrackAdminDto>> GetAllForAdminAsync(int page = 1, int pageSize = 20);

    /// <summary>Approve a pending track. Makes it visible to the public.</summary>
    Task ApproveAsync(int id);

    /// <summary>Reject a pending track with an optional reason. Deletes the file.</summary>
    Task RejectAsync(int id, string? reason);
}
