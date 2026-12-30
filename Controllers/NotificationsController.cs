using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

[Authorize]
public class NotificationsController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
        => _notificationService = notificationService;

    /// <summary>Get paginated notifications for the current user.</summary>
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _notificationService.GetNotificationsAsync(
            CurrentUserId!, page, Math.Clamp(pageSize, 1, 50));
        return OkResponse(result);
    }

    /// <summary>Get unread notification count.</summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var count = await _notificationService.GetUnreadCountAsync(CurrentUserId!);
        return OkResponse(count);
    }

    /// <summary>Mark a single notification as read.</summary>
    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        await _notificationService.MarkAsReadAsync(id, CurrentUserId!);
        return OkResponse(true, "Marked as read.");
    }

    /// <summary>Mark all notifications as read.</summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        await _notificationService.MarkAllAsReadAsync(CurrentUserId!);
        return OkResponse(true, "All notifications marked as read.");
    }

    /// <summary>Delete a notification.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _notificationService.DeleteAsync(id, CurrentUserId!);
        return OkResponse(true, "Notification deleted.");
    }
}
