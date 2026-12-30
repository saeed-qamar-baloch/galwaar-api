namespace RekhtaBalochi.Models.Entities;

public class UserBookmark
{
    public string UserId { get; set; } = string.Empty;
    public virtual ApplicationUser User { get; set; } = null!;

    public int ContentId { get; set; }
    public virtual Content Content { get; set; } = null!;

    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
