using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Notification;
using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Services.Interfaces;

public interface INotificationService
{
    /// <summary>Get paginated notifications for the current user.</summary>
    Task<PagedResponseDto<NotificationDto>> GetNotificationsAsync(string userId, int page = 1, int pageSize = 20);

    /// <summary>Count of unread notifications for the current user.</summary>
    Task<int> GetUnreadCountAsync(string userId);

    /// <summary>Mark a single notification as read.</summary>
    Task MarkAsReadAsync(int notificationId, string userId);

    /// <summary>Mark all notifications as read for the user.</summary>
    Task MarkAllAsReadAsync(string userId);

    /// <summary>Delete a notification.</summary>
    Task DeleteAsync(int notificationId, string userId);

    // ── Factory helpers called by other services ────────────────────────────

    /// <summary>Notify content owner when someone likes their work.</summary>
    Task NotifyContentLikeAsync(int contentId, string actorUserId);

    /// <summary>Notify poet (if they have a linked user) when someone follows them.</summary>
    Task NotifyFollowAsync(int poetId, string followerUserId);

    /// <summary>Notify content owner when someone comments on their work.</summary>
    Task NotifyNewCommentAsync(int contentId, string actorUserId, int commentId);
}
