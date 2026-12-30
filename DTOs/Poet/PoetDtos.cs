using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.Poet;

public class PoetListDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameInBalochi { get; set; }
    public string? NameInUrdu { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public string? BirthPlace { get; set; }
    public string? Era { get; set; }
    public bool IsVerified { get; set; }
    public bool IsFeatured { get; set; }
    public int ContentCount { get; set; }
    public int FollowerCount { get; set; }
    public DateTime? BirthDate { get; set; }
    public DateTime? DeathDate { get; set; }
}

public class PoetDetailDto : PoetListDto
{
    public string? Bio { get; set; }
    public string? BioInBalochi { get; set; }
    public string? BioInUrdu { get; set; }
    public string? CoverImage { get; set; }
    public string? BirthPlaceInBalochi { get; set; }
    public string? Website { get; set; }
    public string? FacebookUrl { get; set; }
    public string? TwitterUrl { get; set; }
    public string? YoutubeUrl { get; set; }
    public int ViewCount { get; set; }
    public bool IsFollowedByCurrentUser { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePoetDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? NameInBalochi { get; set; }

    [MaxLength(200)]
    public string? NameInUrdu { get; set; }

    [MaxLength(5000)]
    public string? Bio { get; set; }

    [MaxLength(5000)]
    public string? BioInBalochi { get; set; }

    [MaxLength(5000)]
    public string? BioInUrdu { get; set; }

    [MaxLength(500)]
    public string? ProfilePicture { get; set; }

    [MaxLength(500)]
    public string? CoverImage { get; set; }

    public DateTime? BirthDate { get; set; }
    public DateTime? DeathDate { get; set; }

    [MaxLength(200)]
    public string? BirthPlace { get; set; }

    [MaxLength(200)]
    public string? BirthPlaceInBalochi { get; set; }

    [MaxLength(100)]
    public string? Era { get; set; }

    [MaxLength(500)]
    public string? Website { get; set; }

    [MaxLength(500)]
    public string? FacebookUrl { get; set; }

    [MaxLength(500)]
    public string? TwitterUrl { get; set; }

    [MaxLength(500)]
    public string? YoutubeUrl { get; set; }

    public string? UserId { get; set; }
}

public class UpdatePoetDto : CreatePoetDto
{
    public bool IsVerified { get; set; }
    public bool IsActive { get; set; }
    public bool IsFeatured { get; set; }
}

public class PoetFilterParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchTerm { get; set; }
    public string? Era { get; set; }
    public bool? IsVerified { get; set; }
    public bool? IsFeatured { get; set; }
    public string SortBy { get; set; } = "name";
    public bool SortDescending { get; set; } = false;

    /// <summary>When true, only return poets followed by CurrentUserId.</summary>
    public bool FollowedByCurrentUser { get; set; } = false;

    /// <summary>Populated by the controller from the JWT — not bound from query string.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? CurrentUserId { get; set; }
}
