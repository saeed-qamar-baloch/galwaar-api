namespace RekhtaBalochi.Models.Entities;

public class Like
{
    public int Id { get; set; }

    public int ContentId { get; set; }
    public virtual Content Content { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public virtual ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
