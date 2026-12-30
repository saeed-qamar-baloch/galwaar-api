using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.PoemOfDay;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class PoemOfDayService : IPoemOfDayService
{
    private readonly ApplicationDbContext _db;

    public PoemOfDayService(ApplicationDbContext db) => _db = db;

    // ── Public ────────────────────────────────────────────────────────────────

    public Task<PoemOfDayDto?> GetTodayAsync() =>
        GetByDateAsync(DateTime.UtcNow.Date);

    public async Task<PoemOfDayDto?> GetByDateAsync(DateTime date)
    {
        var entry = await _db.PoemsOfDay
            .Include(p => p.Content).ThenInclude(c => c.Poet)
            .FirstOrDefaultAsync(p => p.Date.Date == date.Date);

        return entry is null ? null : ToDto(entry);
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public async Task<IEnumerable<PoemOfDayAdminDto>> GetScheduleAsync(int days = 30)
    {
        var from = DateTime.UtcNow.Date.AddDays(-(days / 2));
        var to   = DateTime.UtcNow.Date.AddDays(days / 2);

        var entries = await _db.PoemsOfDay
            .Include(p => p.Content).ThenInclude(c => c.Poet)
            .Include(p => p.SetByUser)
            .Where(p => p.Date.Date >= from && p.Date.Date <= to)
            .OrderByDescending(p => p.Date)
            .ToListAsync();

        return entries.Select(ToAdminDto);
    }

    public async Task<PoemOfDayAdminDto> SetAsync(SetPoemOfDayDto dto, string adminUserId)
    {
        // Verify poem exists and is published
        var content = await _db.Contents
            .Include(c => c.Poet)
            .FirstOrDefaultAsync(c => c.Id == dto.ContentId && c.IsActive && c.IsPublished)
            ?? throw new KeyNotFoundException($"Published poem with ID {dto.ContentId} not found.");

        var targetDate = dto.Date.Date;

        // Upsert — if a poem is already scheduled for that date, replace it
        var existing = await _db.PoemsOfDay
            .FirstOrDefaultAsync(p => p.Date.Date == targetDate);

        if (existing is not null)
        {
            existing.ContentId   = dto.ContentId;
            existing.AdminNote   = dto.AdminNote?.Trim();
            existing.SetByUserId = adminUserId;
            _db.PoemsOfDay.Update(existing);
        }
        else
        {
            existing = new PoemOfDay
            {
                Date         = targetDate,
                ContentId    = dto.ContentId,
                AdminNote    = dto.AdminNote?.Trim(),
                SetByUserId  = adminUserId,
                CreatedAt    = DateTime.UtcNow,
            };
            _db.PoemsOfDay.Add(existing);
        }

        await _db.SaveChangesAsync();

        // Reload with full navigation so the response is complete
        var result = await _db.PoemsOfDay
            .Include(p => p.Content).ThenInclude(c => c.Poet)
            .Include(p => p.SetByUser)
            .FirstAsync(p => p.Id == existing.Id);

        return ToAdminDto(result);
    }

    public async Task DeleteAsync(int id)
    {
        var entry = await _db.PoemsOfDay.FindAsync(id)
            ?? throw new KeyNotFoundException($"Scheduled poem {id} not found.");

        _db.PoemsOfDay.Remove(entry);
        await _db.SaveChangesAsync();
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static PoemOfDayDto ToDto(PoemOfDay p) => new()
    {
        Id              = p.Id,
        Date            = p.Date.ToString("yyyy-MM-dd"),
        ContentId       = p.ContentId,
        Title           = p.Content.Title,
        TitleInBalochi  = p.Content.TitleInBalochi,
        Slug            = p.Content.Slug,
        FeaturedImage   = p.Content.FeaturedImage,
        PoetName        = p.Content.Poet.Name,
        PoetNameInBalochi = p.Content.Poet.NameInBalochi,
        PoetSlug        = p.Content.Poet.Slug,
        PoetPicture     = p.Content.Poet.ProfilePicture,
        ViewCount       = p.Content.ViewCount,
        LikeCount       = p.Content.LikeCount,
    };

    private static PoemOfDayAdminDto ToAdminDto(PoemOfDay p)
    {
        var today = DateTime.UtcNow.Date;
        var dto   = ToDto(p);
        return new PoemOfDayAdminDto
        {
            Id              = dto.Id,
            Date            = dto.Date,
            ContentId       = dto.ContentId,
            Title           = dto.Title,
            TitleInBalochi  = dto.TitleInBalochi,
            Slug            = dto.Slug,
            FeaturedImage   = dto.FeaturedImage,
            PoetName        = dto.PoetName,
            PoetNameInBalochi = dto.PoetNameInBalochi,
            PoetSlug        = dto.PoetSlug,
            PoetPicture     = dto.PoetPicture,
            ViewCount       = dto.ViewCount,
            LikeCount       = dto.LikeCount,
            AdminNote       = p.AdminNote,
            SetByName       = p.SetByUser is null ? null
                              : $"{p.SetByUser.FirstName} {p.SetByUser.LastName}".Trim(),
            IsToday         = p.Date.Date == today,
            IsPast          = p.Date.Date < today,
        };
    }
}
