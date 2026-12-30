namespace RekhtaBalochi.Models.Entities;

public class BookContent
{
    public int BookId { get; set; }
    public virtual Book Book { get; set; } = null!;

    public int ContentId { get; set; }
    public virtual Content Content { get; set; } = null!;

    public int SortOrder { get; set; } = 0;
    public string? ChapterTitle { get; set; }
}
