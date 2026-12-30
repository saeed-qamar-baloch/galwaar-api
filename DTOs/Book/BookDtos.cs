using System.ComponentModel.DataAnnotations;
using RekhtaBalochi.DTOs.Content;

namespace RekhtaBalochi.DTOs.Book;

public class BookListDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? CoverImage { get; set; }
    public int? PublishedYear { get; set; }
    public string? Publisher { get; set; }
    public bool IsFeatured { get; set; }
    public int ViewCount { get; set; }
    public PoetSummaryDto? Poet { get; set; }
}

public class BookDetailDto : BookListDto
{
    public string? TitleInUrdu { get; set; }
    public string? Description { get; set; }
    public string? DescriptionInBalochi { get; set; }
    public string? ISBN { get; set; }
    public int? PageCount { get; set; }
    public string? Language { get; set; }
    public string? DownloadUrl { get; set; }
    public int DownloadCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateBookDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? TitleInBalochi { get; set; }

    [MaxLength(300)]
    public string? TitleInUrdu { get; set; }

    [MaxLength(3000)]
    public string? Description { get; set; }

    [MaxLength(3000)]
    public string? DescriptionInBalochi { get; set; }

    [MaxLength(500)]
    public string? CoverImage { get; set; }

    public int? PublishedYear { get; set; }

    [MaxLength(300)]
    public string? Publisher { get; set; }

    [MaxLength(30)]
    public string? ISBN { get; set; }

    public int? PageCount { get; set; }

    [MaxLength(50)]
    public string? Language { get; set; }

    [MaxLength(1000)]
    public string? DownloadUrl { get; set; }

    [Required]
    public int PoetId { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; } = false;
}

public class UpdateBookDto : CreateBookDto { }
