using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.AudioTrack;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class AudioTrackService : IAudioTrackService
{
    // ── Configuration constants ───────────────────────────────────────────────

    /// <summary>10 MB hard limit on uploaded audio files.</summary>
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Accepted MIME types. Only pre-compressed formats are allowed so we do not
    /// need server-side re-encoding. WAV / AIFF / FLAC are too large and rejected.
    /// </summary>
    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "audio/mpeg",          // .mp3
        "audio/mp3",
        "audio/ogg",           // .ogg
        "audio/vorbis",
        "audio/opus",          // .opus
        "audio/webm",          // .webm audio
        "audio/mp4",           // .m4a / .aac
        "audio/aac",
        "audio/x-m4a",
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".ogg", ".opus", ".webm", ".m4a", ".aac",
    };

    // ── Dependencies ──────────────────────────────────────────────────────────

    private readonly IUnitOfWork _uow;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<AudioTrackService> _logger;

    public AudioTrackService(IUnitOfWork uow, IWebHostEnvironment env, ILogger<AudioTrackService> logger)
    {
        _uow    = uow;
        _env    = env;
        _logger = logger;
    }

    // ── Upload ────────────────────────────────────────────────────────────────

    public async Task<AudioTrackDto> UploadAsync(
        int contentId,
        IFormFile file,
        UploadAudioTrackDto dto,
        string contributorUserId,
        string contributorFullName)
    {
        // ── 1. Validate the poem exists ──────────────────────────────────────
        var content = await _uow.Contents.Query()
            .FirstOrDefaultAsync(c => c.Id == contentId && c.IsActive && c.IsPublished)
            ?? throw new KeyNotFoundException($"Poem {contentId} not found.");

        // ── 2. File size check ───────────────────────────────────────────────
        if (file.Length == 0)
            throw new InvalidOperationException("Uploaded file is empty.");

        if (file.Length > MaxFileSizeBytes)
            throw new InvalidOperationException(
                $"File is too large ({file.Length / 1024 / 1024:F1} MB). Maximum allowed size is {MaxFileSizeBytes / 1024 / 1024} MB.");

        // ── 3. MIME type + extension check ───────────────────────────────────
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException(
                $"File type '{ext}' is not allowed. Accepted formats: MP3, OGG, OPUS, M4A, AAC, WEBM.");

        var mimeType = file.ContentType;
        if (!AllowedMimeTypes.Contains(mimeType))
        {
            // Some browsers send "application/octet-stream" — fall back to extension check only
            if (!AllowedExtensions.Contains(ext))
                throw new InvalidOperationException(
                    $"MIME type '{mimeType}' is not an accepted audio format.");
        }

        // ── 4. Save file to wwwroot/audio/{year}/{month}/ ───────────────────
        var (relativePath, physicalPath) = await SaveFileAsync(file, ext);

        // ── 5. Create AudioTrack record ──────────────────────────────────────
        var displayName = !string.IsNullOrWhiteSpace(dto.ContributorDisplayName)
            ? dto.ContributorDisplayName.Trim()
            : contributorFullName;

        var track = new AudioTrack
        {
            Title                 = dto.Title.Trim(),
            Description           = dto.Description?.Trim(),
            FileUrl               = relativePath,
            OriginalFileName      = file.FileName,
            FileSizeBytes         = file.Length,
            MimeType              = mimeType,
            ContributorUserId     = contributorUserId,
            ContributorDisplayName = displayName,
            ContentId             = contentId,
            IsApproved            = false,   // requires admin approval
            CreatedAt             = DateTime.UtcNow,
        };

        await _uow.AudioTracks.AddAsync(track);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Audio track {Id} uploaded by user {UserId} for poem {PoemId} — pending approval",
            track.Id, contributorUserId, contentId);

        return ToDto(track);
    }

    // ── Public queries ────────────────────────────────────────────────────────

    public async Task<IEnumerable<AudioTrackDto>> GetApprovedAsync(int contentId)
    {
        var tracks = await _uow.AudioTracks.Query()
            .Where(a => a.ContentId == contentId && a.IsApproved && a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return tracks.Select(ToDto);
    }

    public async Task IncrementPlayCountAsync(int id)
    {
        var track = await _uow.AudioTracks.GetByIdAsync(id);
        if (track is null) return;
        track.PlayCount++;
        _uow.AudioTracks.Update(track);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id, string requestingUserId, bool isAdmin)
    {
        var track = await _uow.AudioTracks.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Audio track {id} not found.");

        // Only the contributor or an admin may delete
        if (!isAdmin && track.ContributorUserId != requestingUserId)
            throw new UnauthorizedAccessException("You do not have permission to delete this track.");

        // Remove physical file
        DeletePhysicalFile(track.FileUrl);

        _uow.AudioTracks.Remove(track);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Audio track {Id} deleted by user {UserId}", id, requestingUserId);
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public async Task<IEnumerable<AudioTrackAdminDto>> GetPendingAsync()
    {
        var tracks = await _uow.AudioTracks.Query()
            .Include(a => a.Content)
            .Where(a => !a.IsApproved && a.IsActive)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        return tracks.Select(ToAdminDto);
    }

    public async Task<IEnumerable<AudioTrackAdminDto>> GetAllForAdminAsync(int page = 1, int pageSize = 20)
    {
        var tracks = await _uow.AudioTracks.Query()
            .Include(a => a.Content)
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return tracks.Select(ToAdminDto);
    }

    public async Task ApproveAsync(int id)
    {
        var track = await _uow.AudioTracks.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Audio track {id} not found.");

        if (track.IsApproved)
            throw new InvalidOperationException("Track is already approved.");

        track.IsApproved  = true;
        track.ApprovedAt  = DateTime.UtcNow;
        track.RejectionReason = null;
        _uow.AudioTracks.Update(track);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Audio track {Id} approved", id);
    }

    public async Task RejectAsync(int id, string? reason)
    {
        var track = await _uow.AudioTracks.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Audio track {id} not found.");

        // Remove the physical file to reclaim disk space
        DeletePhysicalFile(track.FileUrl);

        // Soft-delete the record (keep for audit trail) and store reason
        track.IsActive        = false;
        track.RejectionReason = reason?.Trim();
        _uow.AudioTracks.Update(track);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Audio track {Id} rejected. Reason: {Reason}", id, reason);
    }

    // ── File I/O helpers ──────────────────────────────────────────────────────

    private async Task<(string relativePath, string physicalPath)> SaveFileAsync(IFormFile file, string ext)
    {
        // Build storage path: wwwroot/audio/{year}/{month}/
        var now     = DateTime.UtcNow;
        var subDir  = Path.Combine("audio", now.Year.ToString(), now.Month.ToString("D2"));
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var physDir = Path.Combine(webRoot, subDir);

        Directory.CreateDirectory(physDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var physPath = Path.Combine(physDir, fileName);

        // Stream directly to disk — never load entire file into memory
        await using var stream = new FileStream(physPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
        await file.CopyToAsync(stream);

        // URL served by UseStaticFiles middleware
        var relativePath = $"/{subDir.Replace('\\', '/')}/{fileName}";
        return (relativePath, physPath);
    }

    private void DeletePhysicalFile(string fileUrl)
    {
        try
        {
            if (string.IsNullOrEmpty(fileUrl)) return;
            var webRoot  = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            // fileUrl is like "/audio/2025/06/abc.mp3" — strip leading slash
            var relative = fileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRoot, relative);
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not delete audio file {FileUrl}", fileUrl);
        }
    }

    // ── Mapping helpers ───────────────────────────────────────────────────────

    private static AudioTrackDto ToDto(AudioTrack a) => new()
    {
        Id                    = a.Id,
        Title                 = a.Title,
        Description           = a.Description,
        FileUrl               = a.FileUrl,
        DurationSeconds       = a.DurationSeconds,
        FileSizeBytes         = a.FileSizeBytes,
        MimeType              = a.MimeType,
        PlayCount             = a.PlayCount,
        ContributorDisplayName = a.ContributorDisplayName,
        ContributorUserId     = a.ContributorUserId,
        CreatedAt             = a.CreatedAt,
    };

    private static AudioTrackAdminDto ToAdminDto(AudioTrack a) => new()
    {
        Id                    = a.Id,
        Title                 = a.Title,
        Description           = a.Description,
        FileUrl               = a.FileUrl,
        OriginalFileName      = a.OriginalFileName,
        DurationSeconds       = a.DurationSeconds,
        FileSizeBytes         = a.FileSizeBytes,
        MimeType              = a.MimeType,
        PlayCount             = a.PlayCount,
        ContributorDisplayName = a.ContributorDisplayName,
        ContributorUserId     = a.ContributorUserId,
        IsApproved            = a.IsApproved,
        RejectionReason       = a.RejectionReason,
        ApprovedAt            = a.ApprovedAt,
        ContentId             = a.ContentId,
        ContentTitle          = a.Content?.Title ?? "",
        ContentSlug           = a.Content?.Slug ?? "",
        CreatedAt             = a.CreatedAt,
    };
}
