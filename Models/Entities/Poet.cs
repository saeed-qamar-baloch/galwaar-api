namespace RekhtaBalochi.Models.Entities;

public class Poet
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string? NameInUrdu { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? BioInBalochi { get; set; }
    public string? BioInUrdu { get; set; }
    public string? ProfilePicture { get; set; }
    public string? CoverImage { get; set; }
    public DateTime? BirthDate { get; set; }
    public DateTime? DeathDate { get; set; }
    public string? BirthPlace { get; set; }
    public string? BirthPlaceInBalochi { get; set; }
    public string? Era { get; set; }  // e.g., "Classical", "Modern", "Contemporary"
    public bool IsVerified { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; } = false;
    public int ContentCount { get; set; } = 0;
    public int FollowerCount { get; set; } = 0;
    public int ViewCount { get; set; } = 0;
    public string? Website { get; set; }
    public string? FacebookUrl { get; set; }
    public string? TwitterUrl { get; set; }
    public string? YoutubeUrl { get; set; }
    // Linked user account (optional)
    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public virtual ICollection<Content> Contents { get; set; } = new List<Content>();
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
    public virtual ICollection<Follow> Followers { get; set; } = new List<Follow>();
}
