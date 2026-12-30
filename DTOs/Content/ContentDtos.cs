using RekhtaBalochi.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.Content;

public class ContentListDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string BodyPreview { get; set; } = string.Empty;  // First ~200 chars
    public ContentType ContentType { get; set; }
    public string ContentTypeName => ContentType.ToString();
    public string? FeaturedImage { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? PublishedAt { get; set; }
    public PoetSummaryDto? Poet { get; set; }
    public CategorySummaryDto? Category { get; set; }
    public string? LanguageName { get; set; }
}

public class ContentDetailDto : ContentListDto
{
    public string Body { get; set; } = string.Empty;
    public string? BodyTransliteration { get; set; }
    public string? BodyTranslation { get; set; }
    public string? Meaning { get; set; }
    public string? MeaningInBalochi { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public int FavoriteCount { get; set; }
    public int ShareCount { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public bool IsFavoritedByCurrentUser { get; set; }
    public bool IsBookmarkedByCurrentUser { get; set; }
    public IList<TagSummaryDto> Tags { get; set; } = new List<TagSummaryDto>();
    public IList<AudioTrackDto> AudioTracks { get; set; } = new List<AudioTrackDto>();
    public DateTime CreatedAt { get; set; }
}

public class CreateContentDto
{
    [Required, MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? TitleInBalochi { get; set; }

    [MaxLength(500)]
    public string? TitleInUrdu { get; set; }

    [Required]
    public string Body { get; set; } = string.Empty;

    public string? BodyTransliteration { get; set; }
    public string? BodyTranslation { get; set; }
    public string? Meaning { get; set; }
    public string? MeaningInBalochi { get; set; }

    [Required]
    public ContentType ContentType { get; set; } = ContentType.Poem;

    [Required]
    public int PoetId { get; set; }

    public int? CategoryId { get; set; }
    public int? LanguageId { get; set; }

    [MaxLength(500)]
    public string? FeaturedImage { get; set; }

    [MaxLength(160)]
    public string? MetaTitle { get; set; }

    [MaxLength(320)]
    public string? MetaDescription { get; set; }

    public IList<int> TagIds { get; set; } = new List<int>();
    public bool IsPublished { get; set; } = false;
    public bool IsFeatured { get; set; } = false;
}

public class UpdateContentDto : CreateContentDto { }

public class ContentFilterParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchTerm { get; set; }
    public ContentType? ContentType { get; set; }
    public int? PoetId { get; set; }
    public int? CategoryId { get; set; }
    public int? LanguageId { get; set; }
    public int? TagId { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? IsPublished { get; set; }
    public string SortBy { get; set; } = "publishedAt";
    public bool SortDescending { get; set; } = true;
}

// ── Shared summary DTOs used across features ─────────────────────────────────

public class PoetSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public bool IsVerified { get; set; }
}

public class CategorySummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Color { get; set; }
}

public class TagSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string Slug { get; set; } = string.Empty;
}

public class AudioTrackDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public int? DurationSeconds { get; set; }
    public string? ContributorDisplayName { get; set; }
    public int PlayCount { get; set; }
}
