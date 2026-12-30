namespace RekhtaBalochi.Models.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string? NameInUrdu { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DescriptionInBalochi { get; set; }
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
    public int ContentCount { get; set; } = 0;

    public virtual ICollection<Content> Contents { get; set; } = new List<Content>();
}
