using AutoMapper;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Poet;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class PoetService : IPoetService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<PoetService> _logger;
    private readonly INotificationService _notifications;

    public PoetService(IUnitOfWork uow, IMapper mapper, ILogger<PoetService> logger,
        INotificationService notifications)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
        _notifications = notifications;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PagedResponseDto<PoetListDto>> GetPoetsAsync(PoetFilterParams filter)
    {
        var query = _uow.Poets.Query()
            .Where(p => p.IsActive);

        // Only poets followed by the current user
        if (filter.FollowedByCurrentUser && !string.IsNullOrEmpty(filter.CurrentUserId))
        {
            var followedIds = _uow.Follows.Query()
                .Where(f => f.FollowerId == filter.CurrentUserId)
                .Select(f => f.PoetId);
            query = query.Where(p => followedIds.Contains(p.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.NameInBalochi != null && p.NameInBalochi.ToLower().Contains(term)) ||
                (p.NameInUrdu != null && p.NameInUrdu.ToLower().Contains(term)) ||
                (p.BirthPlace != null && p.BirthPlace.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Era))
            query = query.Where(p => p.Era == filter.Era);

        if (filter.IsVerified.HasValue)
            query = query.Where(p => p.IsVerified == filter.IsVerified.Value);

        if (filter.IsFeatured.HasValue)
            query = query.Where(p => p.IsFeatured == filter.IsFeatured.Value);

        query = filter.SortBy?.ToLower() switch
        {
            "name" => filter.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "contentcount" => filter.SortDescending ? query.OrderByDescending(p => p.ContentCount) : query.OrderBy(p => p.ContentCount),
            "followers" => filter.SortDescending ? query.OrderByDescending(p => p.FollowerCount) : query.OrderBy(p => p.FollowerCount),
            "views" => filter.SortDescending ? query.OrderByDescending(p => p.ViewCount) : query.OrderBy(p => p.ViewCount),
            "createdat" => filter.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Name)
        };

        var totalCount = await query.CountAsync();
        var poets = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResponseDto<PoetListDto>
        {
            Data = _mapper.Map<IEnumerable<PoetListDto>>(poets),
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PoetDetailDto> GetPoetBySlugAsync(string slug, string? currentUserId = null)
    {
        var poet = await _uow.Poets.Query()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive)
            ?? throw new KeyNotFoundException($"Poet '{slug}' not found.");

        var dto = _mapper.Map<PoetDetailDto>(poet);

        if (currentUserId != null)
        {
            dto.IsFollowedByCurrentUser = await _uow.Follows.AnyAsync(
                f => f.PoetId == poet.Id && f.FollowerId == currentUserId);
        }

        return dto;
    }

    public async Task<IEnumerable<PoetListDto>> GetFeaturedPoetsAsync(int count = 10)
    {
        var poets = await _uow.Poets.Query()
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.FollowerCount)
            .Take(count)
            .ToListAsync();

        return _mapper.Map<IEnumerable<PoetListDto>>(poets);
    }

    public async Task<PoetDetailDto> CreatePoetAsync(CreatePoetDto dto)
    {
        var existingSlugs = await _uow.Poets.Query()
            .Select(p => p.Slug)
            .ToListAsync();

        var poet = _mapper.Map<Poet>(dto);
        poet.Slug = SlugHelper.GenerateUniqueSlug(dto.Name, existingSlugs);
        poet.CreatedAt = DateTime.UtcNow;
        poet.UpdatedAt = DateTime.UtcNow;

        await _uow.Poets.AddAsync(poet);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Poet '{Name}' created with ID {Id}", poet.Name, poet.Id);
        return _mapper.Map<PoetDetailDto>(poet);
    }

    public async Task<PoetDetailDto> UpdatePoetAsync(int id, UpdatePoetDto dto)
    {
        var poet = await _uow.Poets.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Poet {id} not found.");

        // Regenerate slug only if name changed
        if (!string.Equals(poet.Name, dto.Name, StringComparison.OrdinalIgnoreCase))
        {
            var existingSlugs = await _uow.Poets.Query()
                .Where(p => p.Id != id)
                .Select(p => p.Slug)
                .ToListAsync();
            poet.Slug = SlugHelper.GenerateUniqueSlug(dto.Name, existingSlugs);
        }

        _mapper.Map(dto, poet);
        poet.UpdatedAt = DateTime.UtcNow;

        _uow.Poets.Update(poet);
        await _uow.SaveChangesAsync();

        return _mapper.Map<PoetDetailDto>(poet);
    }

    public async Task DeletePoetAsync(int id)
    {
        var poet = await _uow.Poets.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Poet {id} not found.");

        // Soft delete
        poet.IsActive = false;
        poet.UpdatedAt = DateTime.UtcNow;
        _uow.Poets.Update(poet);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Poet {Id} soft-deleted", id);
    }

    public async Task<bool> FollowPoetAsync(int poetId, string userId)
    {
        var poet = await _uow.Poets.GetByIdAsync(poetId)
            ?? throw new KeyNotFoundException($"Poet {poetId} not found.");

        var alreadyFollowing = await _uow.Follows.AnyAsync(
            f => f.PoetId == poetId && f.FollowerId == userId);

        if (alreadyFollowing) return false;

        await _uow.Follows.AddAsync(new Follow
        {
            PoetId = poetId,
            FollowerId = userId,
            CreatedAt = DateTime.UtcNow
        });

        poet.FollowerCount++;
        _uow.Poets.Update(poet);
        await _uow.SaveChangesAsync();

        // Fire-and-forget notification
        _ = _notifications.NotifyFollowAsync(poetId, userId);

        return true;
    }

    public async Task<bool> UnfollowPoetAsync(int poetId, string userId)
    {
        var follow = await _uow.Follows.FirstOrDefaultAsync(
            f => f.PoetId == poetId && f.FollowerId == userId);

        if (follow == null) return false;

        _uow.Follows.Remove(follow);

        var poet = await _uow.Poets.GetByIdAsync(poetId);
        if (poet != null && poet.FollowerCount > 0)
        {
            poet.FollowerCount--;
            _uow.Poets.Update(poet);
        }

        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task IncrementViewCountAsync(int poetId)
    {
        var poet = await _uow.Poets.GetByIdAsync(poetId);
        if (poet == null) return;

        poet.ViewCount++;
        _uow.Poets.Update(poet);
        await _uow.SaveChangesAsync();
    }
}
