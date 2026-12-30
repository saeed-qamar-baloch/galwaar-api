using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/audio-tracks")]
public class AdminAudioTracksController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public AdminAudioTracksController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? contentId = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.AudioTracks.Include(a => a.Content).AsQueryable();
        if (contentId.HasValue) query = query.Where(a => a.ContentId == contentId.Value);
        var total = await query.CountAsync();
        var tracks = await query.OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return OkResponse(new { data = tracks, total, page, pageSize });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAudioTrackDto dto)
    {
        var track = new AudioTrack
        {
            Title = dto.Title,
            Description = dto.Description,
            FileUrl = dto.FileUrl,
            DurationSeconds = dto.DurationSeconds,
            ContributorDisplayName = dto.ContributorDisplayName,
            MimeType = dto.MimeType,
            ContentId = dto.ContentId,
            IsApproved = true,   // admin-created tracks are auto-approved
            CreatedAt = DateTime.UtcNow
        };
        _db.AudioTracks.Add(track);
        await _db.SaveChangesAsync();
        return OkResponse(track, "Audio track created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateAudioTrackDto dto)
    {
        var track = await _db.AudioTracks.FindAsync(id);
        if (track == null) return NotFound();
        track.Title = dto.Title;
        track.Description = dto.Description;
        track.FileUrl = dto.FileUrl;
        track.DurationSeconds = dto.DurationSeconds;
        track.ContributorDisplayName = dto.ContributorDisplayName;
        track.MimeType = dto.MimeType;
        await _db.SaveChangesAsync();
        return OkResponse(track, "Audio track updated.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var track = await _db.AudioTracks.FindAsync(id);
        if (track == null) return NotFound();
        track.IsActive = false;
        await _db.SaveChangesAsync();
        return OkResponse<object?>(null, "Audio track deleted.");
    }
}
