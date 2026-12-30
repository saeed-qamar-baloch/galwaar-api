using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Models.Entities;

public class Notification
{
    public int Id { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public string? ActionUrl { get; set; }

    public string UserId { get; set; } = string.Empty;
    public virtual ApplicationUser User { get; set; } = null!;

    public int? RelatedContentId { get; set; }
    public int? RelatedPoetId { get; set; }
    public int? RelatedCommentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
