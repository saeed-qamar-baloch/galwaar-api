namespace RekhtaBalochi.Models.Entities;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
    public int UsageCount { get; set; } = 0;
    public bool IsActive { get; set; } = true;

    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
}
