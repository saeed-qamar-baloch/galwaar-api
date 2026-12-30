using RekhtaBalochi.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.Admin;

public class DashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalPoets { get; set; }
    public int TotalContents { get; set; }
    public int TotalBooks { get; set; }
    public int TotalComments { get; set; }
    public int TotalLikes { get; set; }
    public int TotalViews { get; set; }
    public int PendingContents { get; set; }
    public int PendingComments { get; set; }
    public int NewUsersToday { get; set; }
    public int NewContentToday { get; set; }
    public IList<ContentTypeStatDto> ContentByType { get; set; } = new List<ContentTypeStatDto>();
    public IList<TopPoetDto> TopPoets { get; set; } = new List<TopPoetDto>();
    public IList<RecentActivityDto> RecentActivity { get; set; } = new List<RecentActivityDto>();
}

public class ContentTypeStatDto
{
    public ContentType ContentType { get; set; }
    public string Name => ContentType.ToString();
    public int Count { get; set; }
}

public class TopPoetDto
{
    public int PoetId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public int ContentCount { get; set; }
    public int ViewCount { get; set; }
    public int FollowerCount { get; set; }
}

public class RecentActivityDto
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminUserListDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public bool IsActive { get; set; }
    public bool IsBanned { get; set; }
    public string? BanReason { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
}

public class AdminUpdateUserDto
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    public bool IsActive { get; set; } = true;
    public IList<string> Roles { get; set; } = new List<string>();
}

public class BanUserDto
{
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class AdminContentFilterParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SearchTerm { get; set; }
    public ContentType? ContentType { get; set; }
    public int? PoetId { get; set; }
    public bool? IsPublished { get; set; }
    public bool? IsApproved { get; set; }
    public bool? IsFeatured { get; set; }
    public string SortBy { get; set; } = "createdAt";
    public bool SortDescending { get; set; } = true;
}

public class CreateAudioTrackDto
{
    [Required, MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required, MaxLength(1000)]
    public string FileUrl { get; set; } = string.Empty;

    public int? DurationSeconds { get; set; }

    [MaxLength(200)]
    public string? ContributorDisplayName { get; set; }

    [MaxLength(50)]
    public string? MimeType { get; set; }

    [Required]
    public int ContentId { get; set; }
}

public class CreateCategoryDto
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? NameInBalochi { get; set; }

    [MaxLength(150)]
    public string? NameInUrdu { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(1000)]
    public string? DescriptionInBalochi { get; set; }

    [MaxLength(100)]
    public string? Icon { get; set; }

    [MaxLength(20)]
    public string? Color { get; set; }

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
}

public class UpdateCategoryDto : CreateCategoryDto { }

public class CreateTagDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? NameInBalochi { get; set; }
}

public class CreateLanguageDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? NativeName { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Script { get; set; }

    public bool IsRightToLeft { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
}
