using AutoMapper;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Notification;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IUnitOfWork uow, IMapper mapper, ILogger<NotificationService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
    }

    // ── Queries ──────────────────────────────────────────────────────────────

    public async Task<PagedResponseDto<NotificationDto>> GetNotificationsAsync(
        string userId, int page = 1, int pageSize = 20)
    {
        var query = _uow.Notifications.Query()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResponseDto<NotificationDto>
        {
            Data = items.Select(Map),
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    public async Task<int> GetUnreadCountAsync(string userId)
        => await _uow.Notifications.Query()
               .CountAsync(n => n.UserId == userId && !n.IsRead);

    // ── Mutations ────────────────────────────────────────────────────────────

    public async Task MarkAsReadAsync(int notificationId, string userId)
    {
        var n = await _uow.Notifications.FirstOrDefaultAsync(
            x => x.Id == notificationId && x.UserId == userId);
        if (n is null || n.IsRead) return;

        n.IsRead = true;
        n.ReadAt  = DateTime.UtcNow;
        _uow.Notifications.Update(n);
        await _uow.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(string userId)
    {
        var unread = await _uow.Notifications.Query()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        if (unread.Count == 0) return;

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt  = now;
            _uow.Notifications.Update(n);
        }
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int notificationId, string userId)
    {
        var n = await _uow.Notifications.FirstOrDefaultAsync(
            x => x.Id == notificationId && x.UserId == userId);
        if (n is null) return;

        _uow.Notifications.Remove(n);
        await _uow.SaveChangesAsync();
    }

    // ── Factory helpers ──────────────────────────────────────────────────────

    public async Task NotifyContentLikeAsync(int contentId, string actorUserId)
    {
        try
        {
            var content = await _uow.Contents.Query()
                .Include(c => c.Poet)
                .FirstOrDefaultAsync(c => c.Id == contentId);

            if (content is null) return;

            // Find the owner user: content has an optional AuthorId, otherwise
            // fall back to the poet's linked user.
            var ownerId = content.SubmittedByUserId ?? content.Poet?.UserId;
            if (string.IsNullOrEmpty(ownerId) || ownerId == actorUserId) return;

            // Don't spam — skip if liked in the last 60 min by same actor
            var recent = await _uow.Notifications.AnyAsync(n =>
                n.UserId == ownerId &&
                n.Type == NotificationType.ContentLike &&
                n.RelatedContentId == contentId &&
                n.CreatedAt > DateTime.UtcNow.AddHours(-1));
            if (recent) return;

            await CreateAsync(new Notification
            {
                UserId           = ownerId,
                Type             = NotificationType.ContentLike,
                Message          = $"Someone liked your poem \"{content.Title}\".",
                ActionUrl        = $"/poetry/{content.Slug}",
                RelatedContentId = contentId,
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create ContentLike notification for content {Id}", contentId);
        }
    }

    public async Task NotifyFollowAsync(int poetId, string followerUserId)
    {
        try
        {
            var poet = await _uow.Poets.Query()
                .FirstOrDefaultAsync(p => p.Id == poetId);

            if (poet?.UserId is null || poet.UserId == followerUserId) return;

            await CreateAsync(new Notification
            {
                UserId        = poet.UserId,
                Type          = NotificationType.NewFollower,
                Message       = "Someone started following you.",
                ActionUrl     = $"/poets/{poet.Slug}",
                RelatedPoetId = poetId,
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create NewFollower notification for poet {Id}", poetId);
        }
    }

    public async Task NotifyNewCommentAsync(int contentId, string actorUserId, int commentId)
    {
        try
        {
            var content = await _uow.Contents.Query()
                .Include(c => c.Poet)
                .FirstOrDefaultAsync(c => c.Id == contentId);

            if (content is null) return;

            var ownerId = content.SubmittedByUserId ?? content.Poet?.UserId;
            if (string.IsNullOrEmpty(ownerId) || ownerId == actorUserId) return;

            await CreateAsync(new Notification
            {
                UserId            = ownerId,
                Type              = NotificationType.NewComment,
                Message           = $"New comment on your poem \"{content.Title}\".",
                ActionUrl         = $"/poetry/{content.Slug}",
                RelatedContentId  = contentId,
                RelatedCommentId  = commentId,
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create NewComment notification for content {Id}", contentId);
        }
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private async Task CreateAsync(Notification n)
    {
        n.CreatedAt = DateTime.UtcNow;
        await _uow.Notifications.AddAsync(n);
        await _uow.SaveChangesAsync();
    }

    private static NotificationDto Map(Notification n) => new()
    {
        Id               = n.Id,
        Type             = n.Type,
        TypeLabel        = n.Type.ToString(),
        Message          = n.Message,
        ActionUrl        = n.ActionUrl,
        IsRead           = n.IsRead,
        RelatedContentId = n.RelatedContentId,
        RelatedPoetId    = n.RelatedPoetId,
        RelatedCommentId = n.RelatedCommentId,
        CreatedAt        = n.CreatedAt,
        ReadAt           = n.ReadAt,
    };
}
