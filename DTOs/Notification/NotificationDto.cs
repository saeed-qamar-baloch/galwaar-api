using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.DTOs.Notification;

public class NotificationDto
{
    public int Id { get; set; }
    public NotificationType Type { get; set; }
    public string TypeLabel { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public int? RelatedContentId { get; set; }
    public int? RelatedPoetId { get; set; }
    public int? RelatedCommentId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}
