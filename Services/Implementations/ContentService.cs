using AutoMapper;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Content;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class ContentService : IContentService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<ContentService> _logger;
    private readonly INotificationService _notifications;

    public ContentService(IUnitOfWork uow, IMapper mapper, ILogger<ContentService> logger,
        INotificationService notifications)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
        _notifications = notifications;
    }

    public async Task<PagedResponseDto<ContentListDto>> GetContentsAsync(ContentFilterParams filter, string? currentUserId = null)
    {
        var query = _uow.Contents.Query()
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Include(c => c.Language)
            .Where(c => c.IsActive);

        // Apply IsPublished filter — defaults to true (published only) when not specified
        if (filter.IsPublished.HasValue)
            query = query.Where(c => c.IsPublished == filter.IsPublished.Value);
        else
            query = query.Where(c => c.IsPublished);

        // Filters
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.ToLower();
            query = query.Where(c =>
                c.Title.ToLower().Contains(term) ||
                (c.TitleInBalochi != null && c.TitleInBalochi.ToLower().Contains(term)) ||
                c.Body.ToLower().Contains(term) ||
                c.Poet.Name.ToLower().Contains(term));
        }

        if (filter.ContentType.HasValue)
            query = query.Where(c => c.ContentType == filter.ContentType.Value);

        if (filter.PoetId.HasValue)
            query = query.Where(c => c.PoetId == filter.PoetId.Value);

        if (filter.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == filter.CategoryId.Value);

        if (filter.LanguageId.HasValue)
            query = query.Where(c => c.LanguageId == filter.LanguageId.Value);

        if (filter.TagId.HasValue)
            query = query.Where(c => c.ContentTags.Any(ct => ct.TagId == filter.TagId.Value));

        if (filter.IsFeatured.HasValue)
            query = query.Where(c => c.IsFeatured == filter.IsFeatured.Value);

        // Sort
        query = filter.SortBy?.ToLower() switch
        {
            "views" => filter.SortDescending ? query.OrderByDescending(c => c.ViewCount) : query.OrderBy(c => c.ViewCount),
            "likes" => filter.SortDescending ? query.OrderByDescending(c => c.LikeCount) : query.OrderBy(c => c.LikeCount),
            "comments" => filter.SortDescending ? query.OrderByDescending(c => c.CommentCount) : query.OrderBy(c => c.CommentCount),
            "title" => filter.SortDescending ? query.OrderByDescending(c => c.Title) : query.OrderBy(c => c.Title),
            _ => filter.SortDescending ? query.OrderByDescending(c => c.PublishedAt) : query.OrderBy(c => c.PublishedAt)
        };

        var totalCount = await query.CountAsync();
        var contents = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResponseDto<ContentListDto>
        {
            Data = _mapper.Map<IEnumerable<ContentListDto>>(contents),
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ContentDetailDto> GetContentBySlugAsync(string slug, string? currentUserId = null, bool ignorePublishedFilter = false)
    {
        var query = _uow.Contents.Query()
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Include(c => c.Language)
            .Include(c => c.ContentTags).ThenInclude(ct => ct.Tag)
            .Include(c => c.AudioTracks.Where(a => a.IsActive && a.IsApproved))
            .Where(c => c.Slug == slug && c.IsActive);

        if (!ignorePublishedFilter)
            query = query.Where(c => c.IsPublished);

        var content = await query.FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException($"Content '{slug}' not found.");

        var dto = _mapper.Map<ContentDetailDto>(content);

        if (currentUserId != null)
        {
            dto.IsLikedByCurrentUser = await _uow.Likes.AnyAsync(
                l => l.ContentId == content.Id && l.UserId == currentUserId);
            dto.IsFavoritedByCurrentUser = await _uow.UserFavorites.AnyAsync(
                f => f.ContentId == content.Id && f.UserId == currentUserId);
            dto.IsBookmarkedByCurrentUser = await _uow.UserBookmarks.AnyAsync(
                b => b.ContentId == content.Id && b.UserId == currentUserId);
        }

        return dto;
    }

    public async Task<IEnumerable<ContentListDto>> GetFeaturedContentsAsync(int count = 10)
    {
        var contents = await _uow.Contents.Query()
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Where(c => c.IsActive && c.IsPublished && c.IsFeatured)
            .OrderByDescending(c => c.PublishedAt)
            .Take(count)
            .ToListAsync();

        return _mapper.Map<IEnumerable<ContentListDto>>(contents);
    }

    public async Task<IEnumerable<ContentListDto>> GetTrendingContentsAsync(int count = 10)
    {
        // Trending = most views in last 7 days approximated by total views
        var contents = await _uow.Contents.Query()
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Where(c => c.IsActive && c.IsPublished)
            .OrderByDescending(c => c.ViewCount)
            .Take(count)
            .ToListAsync();

        return _mapper.Map<IEnumerable<ContentListDto>>(contents);
    }

    public async Task<IEnumerable<ContentListDto>> GetRelatedContentsAsync(int contentId, int count = 6)
    {
        // Load the source content with its tags
        var source = await _uow.Contents.Query()
            .Include(c => c.ContentTags)
            .FirstOrDefaultAsync(c => c.Id == contentId);

        if (source is null) return Enumerable.Empty<ContentListDto>();

        var sourceTagIds = source.ContentTags.Select(ct => ct.TagId).ToHashSet();

        // Fetch candidates: published, active, not the source itself
        var candidates = await _uow.Contents.Query()
            .Include(c => c.Poet)
            .Include(c => c.Category)
            .Include(c => c.ContentTags)
            .Where(c => c.IsActive && c.IsPublished && c.IsApproved && c.Id != contentId)
            .ToListAsync();

        // Score each candidate
        var scored = candidates
            .Select(c => new
            {
                Content = c,
                Score   =
                    // Shared tags: most important signal (+3 each)
                    c.ContentTags.Count(ct => sourceTagIds.Contains(ct.TagId)) * 3
                    // Same category (+2)
                    + (c.CategoryId.HasValue && c.CategoryId == source.CategoryId ? 2 : 0)
                    // Same poet (+1)
                    + (c.PoetId == source.PoetId ? 1 : 0)
            })
            .Where(x => x.Score > 0)                    // must share at least one signal
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Content.LikeCount) // tie-break: most liked
            .Take(count)
            .Select(x => x.Content)
            .ToList();

        // If we don't have enough, pad with same-poet content (no score requirement)
        if (scored.Count < count)
        {
            var existingIds = scored.Select(c => c.Id).ToHashSet();
            existingIds.Add(contentId);

            var padding = await _uow.Contents.Query()
                .Include(c => c.Poet)
                .Include(c => c.Category)
                .Where(c => c.IsActive && c.IsPublished && c.IsApproved
                            && c.PoetId == source.PoetId
                            && !existingIds.Contains(c.Id))
                .OrderByDescending(c => c.LikeCount)
                .Take(count - scored.Count)
                .ToListAsync();

            scored.AddRange(padding);
        }

        return _mapper.Map<IEnumerable<ContentListDto>>(scored);
    }

    public async Task<ContentDetailDto> CreateContentAsync(CreateContentDto dto, string submittedByUserId)
    {
        var existingSlugs = await _uow.Contents.Query()
            .Select(c => c.Slug)
            .ToListAsync();

        var content = _mapper.Map<Content>(dto);
        content.Slug = SlugHelper.GenerateUniqueSlug(dto.Title, existingSlugs);
        content.SubmittedByUserId = submittedByUserId;
        content.CreatedAt = DateTime.UtcNow;
        content.UpdatedAt = DateTime.UtcNow;

        if (dto.IsPublished)
            content.PublishedAt = DateTime.UtcNow;

        await _uow.Contents.AddAsync(content);
        await _uow.SaveChangesAsync();

        // Attach tags
        if (dto.TagIds.Any())
        {
            var contentTags = dto.TagIds.Select(tagId => new ContentTag
            {
                ContentId = content.Id,
                TagId = tagId
            });
            await _uow.ContentTags.AddRangeAsync(contentTags);
            await _uow.SaveChangesAsync();

            // Update tag usage counts
            foreach (var tagId in dto.TagIds)
            {
                var tag = await _uow.Tags.GetByIdAsync(tagId);
                if (tag != null)
                {
                    tag.UsageCount++;
                    _uow.Tags.Update(tag);
                }
            }
            await _uow.SaveChangesAsync();
        }

        // Update poet content count
        var poet = await _uow.Poets.GetByIdAsync(dto.PoetId);
        if (poet != null)
        {
            poet.ContentCount++;
            _uow.Poets.Update(poet);
        }

        // Update category content count
        if (dto.CategoryId.HasValue)
        {
            var category = await _uow.Categories.GetByIdAsync(dto.CategoryId.Value);
            if (category != null)
            {
                category.ContentCount++;
                _uow.Categories.Update(category);
            }
        }

        await _uow.SaveChangesAsync();

        _logger.LogInformation("Content '{Title}' created with ID {Id}", content.Title, content.Id);
        return await GetContentBySlugAsync(content.Slug);
    }

    public async Task<ContentDetailDto> UpdateContentAsync(int id, UpdateContentDto dto)
    {
        var content = await _uow.Contents.Query()
            .Include(c => c.ContentTags)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Content {id} not found.");

        var oldSlug = content.Slug;

        if (!string.Equals(content.Title, dto.Title, StringComparison.OrdinalIgnoreCase))
        {
            var existingSlugs = await _uow.Contents.Query()
                .Where(c => c.Id != id)
                .Select(c => c.Slug)
                .ToListAsync();
            content.Slug = SlugHelper.GenerateUniqueSlug(dto.Title, existingSlugs);
        }

        _mapper.Map(dto, content);
        content.UpdatedAt = DateTime.UtcNow;

        if (dto.IsPublished && !content.PublishedAt.HasValue)
            content.PublishedAt = DateTime.UtcNow;

        // Update tags — remove old, add new
        var existingTagIds = content.ContentTags.Select(ct => ct.TagId).ToList();
        var toRemove = content.ContentTags.Where(ct => !dto.TagIds.Contains(ct.TagId)).ToList();
        var toAdd = dto.TagIds.Where(tagId => !existingTagIds.Contains(tagId))
            .Select(tagId => new ContentTag { ContentId = id, TagId = tagId }).ToList();

        _uow.ContentTags.RemoveRange(toRemove);
        await _uow.ContentTags.AddRangeAsync(toAdd);

        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();

        return await GetContentBySlugAsync(content.Slug);
    }

    public async Task DeleteContentAsync(int id)
    {
        var content = await _uow.Contents.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Content {id} not found.");

        content.IsActive = false;
        content.UpdatedAt = DateTime.UtcNow;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Content {Id} soft-deleted", id);
    }

    public async Task PublishContentAsync(int id)
    {
        var content = await _uow.Contents.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Content {id} not found.");

        content.IsPublished = true;
        content.PublishedAt ??= DateTime.UtcNow;
        content.UpdatedAt = DateTime.UtcNow;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();
    }

    public async Task UnpublishContentAsync(int id)
    {
        var content = await _uow.Contents.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Content {id} not found.");

        content.IsPublished = false;
        content.UpdatedAt = DateTime.UtcNow;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();
    }

    public async Task ApproveContentAsync(int id)
    {
        var content = await _uow.Contents.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Content {id} not found.");

        content.IsApproved = true;
        content.UpdatedAt = DateTime.UtcNow;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();
    }

    public async Task<bool> ToggleLikeAsync(int contentId, string userId)
    {
        var content = await _uow.Contents.GetByIdAsync(contentId)
            ?? throw new KeyNotFoundException($"Content {contentId} not found.");

        var existing = await _uow.Likes.FirstOrDefaultAsync(
            l => l.ContentId == contentId && l.UserId == userId);

        if (existing != null)
        {
            _uow.Likes.Remove(existing);
            content.LikeCount = Math.Max(0, content.LikeCount - 1);
            _uow.Contents.Update(content);
            await _uow.SaveChangesAsync();
            return false; // unliked
        }

        await _uow.Likes.AddAsync(new Like
        {
            ContentId = contentId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
        content.LikeCount++;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();

        // Fire-and-forget notification (non-blocking)
        _ = _notifications.NotifyContentLikeAsync(contentId, userId);

        return true; // liked
    }

    public async Task<bool> ToggleFavoriteAsync(int contentId, string userId)
    {
        var content = await _uow.Contents.GetByIdAsync(contentId)
            ?? throw new KeyNotFoundException($"Content {contentId} not found.");

        var existing = await _uow.UserFavorites.FirstOrDefaultAsync(
            f => f.ContentId == contentId && f.UserId == userId);

        if (existing != null)
        {
            _uow.UserFavorites.Remove(existing);
            content.FavoriteCount = Math.Max(0, content.FavoriteCount - 1);
            _uow.Contents.Update(content);
            await _uow.SaveChangesAsync();
            return false;
        }

        await _uow.UserFavorites.AddAsync(new UserFavorite
        {
            ContentId = contentId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
        content.FavoriteCount++;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleBookmarkAsync(int contentId, string userId)
    {
        _ = await _uow.Contents.GetByIdAsync(contentId)
            ?? throw new KeyNotFoundException($"Content {contentId} not found.");

        var existing = await _uow.UserBookmarks.FirstOrDefaultAsync(
            b => b.ContentId == contentId && b.UserId == userId);

        if (existing != null)
        {
            _uow.UserBookmarks.Remove(existing);
            await _uow.SaveChangesAsync();
            return false;
        }

        await _uow.UserBookmarks.AddAsync(new UserBookmark
        {
            ContentId = contentId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task IncrementViewCountAsync(int contentId)
    {
        var content = await _uow.Contents.GetByIdAsync(contentId);
        if (content == null) return;

        content.ViewCount++;
        _uow.Contents.Update(content);
        await _uow.SaveChangesAsync();
    }

    public async Task<PagedResponseDto<ContentListDto>> GetUserFavoritesAsync(string userId, int page, int pageSize)
    {
        var query = _uow.UserFavorites.Query()
            .Where(f => f.UserId == userId)
            .Include(f => f.Content).ThenInclude(c => c.Poet)
            .Include(f => f.Content).ThenInclude(c => c.Category)
            .OrderByDescending(f => f.CreatedAt);

        var total = await query.CountAsync();
        var favorites = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResponseDto<ContentListDto>
        {
            Data = _mapper.Map<IEnumerable<ContentListDto>>(favorites.Select(f => f.Content)),
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PagedResponseDto<ContentListDto>> GetUserBookmarksAsync(string userId, int page, int pageSize)
    {
        var query = _uow.UserBookmarks.Query()
            .Where(b => b.UserId == userId)
            .Include(b => b.Content).ThenInclude(c => c.Poet)
            .Include(b => b.Content).ThenInclude(c => c.Category)
            .OrderByDescending(b => b.CreatedAt);

        var total = await query.CountAsync();
        var bookmarks = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResponseDto<ContentListDto>
        {
            Data = _mapper.Map<IEnumerable<ContentListDto>>(bookmarks.Select(b => b.Content)),
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }
}
