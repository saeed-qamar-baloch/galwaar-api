using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMapper _mapper;
    private readonly ILogger<AdminService> _logger;

    public AdminService(
        IUnitOfWork uow,
        UserManager<ApplicationUser> userManager,
        IMapper mapper,
        ILogger<AdminService> logger)
    {
        _uow = uow;
        _userManager = userManager;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var today = DateTime.UtcNow.Date;

        var totalUsers = await _userManager.Users.CountAsync();
        var totalPoets = await _uow.Poets.CountAsync(p => p.IsActive);
        var totalContents = await _uow.Contents.CountAsync(c => c.IsActive);
        var totalBooks = await _uow.Books.CountAsync(b => b.IsActive);
        var totalComments = await _uow.Comments.CountAsync(c => c.IsActive);
        var totalLikes = await _uow.Likes.CountAsync();
        var pendingContents = await _uow.Contents.CountAsync(c => c.IsActive && !c.IsApproved);
        var pendingComments = await _uow.Comments.CountAsync(c => c.IsActive && !c.IsApproved);
        var newUsersToday = await _userManager.Users.CountAsync(u => u.CreatedAt >= today);
        var newContentToday = await _uow.Contents.CountAsync(c => c.CreatedAt >= today);

        var totalViews = await _uow.Contents.Query().SumAsync(c => c.ViewCount);

        // Content by type
        var contentByType = await _uow.Contents.Query()
            .Where(c => c.IsActive)
            .GroupBy(c => c.ContentType)
            .Select(g => new ContentTypeStatDto { ContentType = g.Key, Count = g.Count() })
            .ToListAsync();

        // Top poets
        var topPoets = await _uow.Poets.Query()
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.ViewCount)
            .Take(5)
            .Select(p => new TopPoetDto
            {
                PoetId = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                ProfilePicture = p.ProfilePicture,
                ContentCount = p.ContentCount,
                ViewCount = p.ViewCount,
                FollowerCount = p.FollowerCount
            })
            .ToListAsync();

        // Recent admin activity
        var recentActivity = await _uow.AdminLogs.Query()
            .Include(a => a.AdminUser)
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .Select(a => new RecentActivityDto
            {
                Type = a.EntityType,
                Description = a.Description ?? a.Action.ToString(),
                UserId = a.AdminUserId,
                UserName = a.AdminUser.UserName,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        return new DashboardStatsDto
        {
            TotalUsers = totalUsers,
            TotalPoets = totalPoets,
            TotalContents = totalContents,
            TotalBooks = totalBooks,
            TotalComments = totalComments,
            TotalLikes = totalLikes,
            TotalViews = totalViews,
            PendingContents = pendingContents,
            PendingComments = pendingComments,
            NewUsersToday = newUsersToday,
            NewContentToday = newContentToday,
            ContentByType = contentByType,
            TopPoets = topPoets,
            RecentActivity = recentActivity
        };
    }

    public async Task<PagedResponseDto<AdminUserListDto>> GetUsersAsync(int page, int pageSize, string? search)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(u =>
                u.Email!.ToLower().Contains(term) ||
                u.UserName!.ToLower().Contains(term) ||
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var dtos = new List<AdminUserListDto>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var dto = _mapper.Map<AdminUserListDto>(u);
            dto.Roles = roles;
            dtos.Add(dto);
        }

        return new PagedResponseDto<AdminUserListDto>
        {
            Data = dtos,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<AdminUserListDto> GetUserByIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var dto = _mapper.Map<AdminUserListDto>(user);
        dto.Roles = roles;
        return dto;
    }

    public async Task<AdminUserListDto> UpdateUserAsync(string userId, AdminUpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        if (!string.IsNullOrWhiteSpace(dto.FirstName)) user.FirstName = dto.FirstName;
        if (!string.IsNullOrWhiteSpace(dto.LastName)) user.LastName = dto.LastName;
        user.IsActive = dto.IsActive;

        await _userManager.UpdateAsync(user);

        // Sync roles
        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        if (dto.Roles.Any())
            await _userManager.AddToRolesAsync(user, dto.Roles);

        return await GetUserByIdAsync(userId);
    }

    public async Task BanUserAsync(string userId, BanUserDto dto, string adminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsBanned = true;
        user.BanReason = dto.Reason;
        user.BannedAt = DateTime.UtcNow;
        user.IsActive = false;
        // Revoke sessions
        user.RefreshToken = null;
        user.RefreshTokenExpiresAt = null;

        await _userManager.UpdateAsync(user);
        await LogActionAsync(adminUserId, AdminLogAction.Ban, "User", userId, $"Banned: {dto.Reason}");
    }

    public async Task UnbanUserAsync(string userId, string adminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsBanned = false;
        user.BanReason = null;
        user.BannedAt = null;
        user.IsActive = true;

        await _userManager.UpdateAsync(user);
        await LogActionAsync(adminUserId, AdminLogAction.Unban, "User", userId, "Unbanned");
    }

    public async Task DeleteUserAsync(string userId, string adminUserId)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = false;
        user.IsBanned = true;
        user.Email = $"deleted_{userId}@deleted.com";
        user.UserName = $"deleted_{userId}";
        user.NormalizedEmail = user.Email.ToUpper();
        user.NormalizedUserName = user.UserName.ToUpper();

        await _userManager.UpdateAsync(user);
        await LogActionAsync(adminUserId, AdminLogAction.Delete, "User", userId, "User deleted");
    }

    public async Task LogActionAsync(
        string adminUserId,
        AdminLogAction action,
        string entityType,
        string? entityId,
        string? description,
        string? ipAddress = null)
    {
        var log = new AdminLog
        {
            AdminUserId = adminUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Description = description,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        };

        await _uow.AdminLogs.AddAsync(log);
        await _uow.SaveChangesAsync();
    }
}
