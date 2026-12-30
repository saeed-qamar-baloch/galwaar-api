using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Services.Interfaces;

public interface IAdminService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<PagedResponseDto<AdminUserListDto>> GetUsersAsync(int page, int pageSize, string? search);
    Task<AdminUserListDto> GetUserByIdAsync(string userId);
    Task<AdminUserListDto> UpdateUserAsync(string userId, AdminUpdateUserDto dto);
    Task BanUserAsync(string userId, BanUserDto dto, string adminUserId);
    Task UnbanUserAsync(string userId, string adminUserId);
    Task DeleteUserAsync(string userId, string adminUserId);
    Task LogActionAsync(string adminUserId, AdminLogAction action, string entityType, string? entityId, string? description, string? ipAddress = null);
}
