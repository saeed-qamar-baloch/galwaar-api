using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Models.Entities;

public class AdminLog
{
    public int Id { get; set; }
    public AdminLogAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;  // e.g., "Content", "Poet", "User"
    public string? EntityId { get; set; }
    public string? Description { get; set; }
    public string? OldValues { get; set; }   // JSON snapshot
    public string? NewValues { get; set; }   // JSON snapshot
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public string AdminUserId { get; set; } = string.Empty;
    public virtual ApplicationUser AdminUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
