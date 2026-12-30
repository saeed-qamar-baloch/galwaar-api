namespace RekhtaBalochi.Models.Entities;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string? TitleInUrdu { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DescriptionInBalochi { get; set; }
    public string? CoverImage { get; set; }
    public int? PublishedYear { get; set; }
    public string? Publisher { get; set; }
    public string? ISBN { get; set; }
    public int? PageCount { get; set; }
    public string? Language { get; set; }
    public string? DownloadUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; } = false;
    public int ViewCount { get; set; } = 0;
    public int DownloadCount { get; set; } = 0;

    public int PoetId { get; set; }
    public virtual Poet Poet { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<BookContent> BookContents { get; set; } = new List<BookContent>();
}
