namespace RekhtaBalochi.Models.Entities;

public class Follow
{
    public string FollowerId { get; set; } = string.Empty;
    public virtual ApplicationUser Follower { get; set; } = null!;

    public int PoetId { get; set; }
    public virtual Poet Poet { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
