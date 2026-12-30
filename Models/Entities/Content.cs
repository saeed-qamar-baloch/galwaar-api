using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Models.Entities;

public class Content
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string? TitleInUrdu { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;           // Original text
    public string? BodyTransliteration { get; set; }           // Romanized / transliterated
    public string? BodyTranslation { get; set; }               // Urdu/English translation
    public string? Meaning { get; set; }                       // Explanation / tafseer
    public string? MeaningInBalochi { get; set; }
    public ContentType ContentType { get; set; } = ContentType.Poem;
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string? FeaturedImage { get; set; }

    // FK relationships
    public int PoetId { get; set; }
    public virtual Poet Poet { get; set; } = null!;

    public int? CategoryId { get; set; }
    public virtual Category? Category { get; set; }

    public int? LanguageId { get; set; }
    public virtual Language? Language { get; set; }

    // Stats
    public int ViewCount { get; set; } = 0;
    public int LikeCount { get; set; } = 0;
    public int CommentCount { get; set; } = 0;
    public int ShareCount { get; set; } = 0;
    public int FavoriteCount { get; set; } = 0;

    // Status
    public bool IsPublished { get; set; } = false;
    public bool IsFeatured { get; set; } = false;
    public bool IsApproved { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Submitted by (for user-submitted content)
    public string? SubmittedByUserId { get; set; }
    public virtual ApplicationUser? SubmittedBy { get; set; }

    // Navigation
    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
    public virtual ICollection<BookContent> BookContents { get; set; } = new List<BookContent>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();
    public virtual ICollection<UserFavorite> Favorites { get; set; } = new List<UserFavorite>();
    public virtual ICollection<UserBookmark> Bookmarks { get; set; } = new List<UserBookmark>();
    public virtual ICollection<AudioTrack> AudioTracks { get; set; } = new List<AudioTrack>();
}
