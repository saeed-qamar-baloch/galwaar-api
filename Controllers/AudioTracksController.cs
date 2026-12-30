using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.AudioTrack;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class AudioTracksController : BaseApiController
{
    private readonly IAudioTrackService _service;

    public AudioTracksController(IAudioTrackService service) => _service = service;

    // ── Public ────────────────────────────────────────────────────────────────

    /// <summary>Get all approved audio recitations for a poem.</summary>
    [HttpGet("content/{contentId:int}")]
    public async Task<IActionResult> GetByPoem(int contentId)
    {
        var tracks = await _service.GetApprovedAsync(contentId);
        return OkResponse(tracks);
    }

    /// <summary>Increment the play count when a user plays a track.</summary>
    [HttpPost("{id:int}/play")]
    public async Task<IActionResult> RecordPlay(int id)
    {
        await _service.IncrementPlayCountAsync(id);
        return OkResponse<object?>(null, "Play count updated.");
    }

    // ── Contributor (authenticated) ───────────────────────────────────────────

    /// <summary>
    /// Upload an audio recitation for a poem.
    /// Accepted formats: MP3, OGG, OPUS, M4A, AAC, WEBM — max 10 MB.
    /// The track will be hidden until an admin approves it.
    /// </summary>
    [HttpPost("content/{contentId:int}")]
    [Authorize]
    [RequestSizeLimit(11_000_000)]          // 11 MB absolute ceiling (headers + file)
    [RequestFormLimits(MultipartBodyLengthLimit = 10_500_000)]
    public async Task<IActionResult> Upload(
        int contentId,
        [FromForm] UploadAudioTrackDto dto,
        IFormFile file)
    {
        if (file is null || file.Length == 0)
            return FailResponse("No file was attached. Please select an audio file.");

        var userId   = CurrentUserId!;
        var fullName = $"{User.FindFirst("firstName")?.Value} {User.FindFirst("lastName")?.Value}".Trim();
        if (string.IsNullOrWhiteSpace(fullName)) fullName = User.Identity?.Name ?? "Contributor";

        try
        {
            var track = await _service.UploadAsync(contentId, file, dto, userId, fullName);
            return OkResponse(track, "Recitation uploaded successfully. It will appear once approved by an admin.");
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse(ex.Message);
        }
    }

    /// <summary>Delete your own audio track.</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteAsync(id, CurrentUserId!, isAdmin: false);
            return OkResponse<object?>(null, "Track deleted.");
        }
        catch (UnauthorizedAccessException ex) { return FailResponse(ex.Message); }
        catch (KeyNotFoundException ex)        { return FailResponse(ex.Message); }
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    /// <summary>List all pending (unapproved) audio tracks.</summary>
    [HttpGet("pending")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetPending()
    {
        var tracks = await _service.GetPendingAsync();
        return OkResponse(tracks);
    }

    /// <summary>List all audio tracks for admin review (paginated).</summary>
    [HttpGet("admin/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var tracks = await _service.GetAllForAdminAsync(page, pageSize);
        return OkResponse(tracks);
    }

    /// <summary>Approve an audio track — makes it visible to the public.</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id)
    {
        try
        {
            await _service.ApproveAsync(id);
            return OkResponse<object?>(null, "Audio track approved and is now public.");
        }
        catch (KeyNotFoundException ex)      { return FailResponse(ex.Message); }
        catch (InvalidOperationException ex) { return FailResponse(ex.Message); }
    }

    /// <summary>Reject and delete an audio track with an optional reason.</summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectAudioTrackDto dto)
    {
        try
        {
            await _service.RejectAsync(id, dto.Reason);
            return OkResponse<object?>(null, "Audio track rejected.");
        }
        catch (KeyNotFoundException ex) { return FailResponse(ex.Message); }
    }

    /// <summary>Admin force-delete any track.</summary>
    [HttpDelete("{id:int}/admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminDelete(int id)
    {
        try
        {
            await _service.DeleteAsync(id, CurrentUserId!, isAdmin: true);
            return OkResponse<object?>(null, "Track deleted.");
        }
        catch (KeyNotFoundException ex) { return FailResponse(ex.Message); }
    }
}
