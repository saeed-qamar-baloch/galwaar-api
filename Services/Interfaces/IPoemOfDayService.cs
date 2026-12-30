using RekhtaBalochi.DTOs.PoemOfDay;

namespace RekhtaBalochi.Services.Interfaces;

public interface IPoemOfDayService
{
    /// <summary>Get today's poem of the day (public). Returns null if none is scheduled.</summary>
    Task<PoemOfDayDto?> GetTodayAsync();

    /// <summary>Get a specific date's poem (public).</summary>
    Task<PoemOfDayDto?> GetByDateAsync(DateTime date);

    // ── Admin ─────────────────────────────────────────────────────────────────

    /// <summary>List scheduled poems (upcoming + recent past), newest first.</summary>
    Task<IEnumerable<PoemOfDayAdminDto>> GetScheduleAsync(int days = 30);

    /// <summary>
    /// Schedule (or replace) the poem for a given date.
    /// If an entry already exists for that date it is overwritten.
    /// </summary>
    Task<PoemOfDayAdminDto> SetAsync(SetPoemOfDayDto dto, string adminUserId);

    /// <summary>Remove the scheduled poem for the given date.</summary>
    Task DeleteAsync(int id);
}
