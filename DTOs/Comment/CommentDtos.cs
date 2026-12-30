using System.ComponentModel.DataAnnotations;

namespace RekhtaBalochi.DTOs.Comment;

public class CommentDto
{
    public int Id { get; set; }
    public string Body { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public int? ParentCommentId { get; set; }
    public IList<CommentDto> Replies { get; set; } = new List<CommentDto>();
    public CommentUserDto User { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public bool IsApproved { get; set; }
    public bool IsCurrentUserOwner { get; set; }
}

public class CommentUserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
}

public class CreateCommentDto
{
    [Required, MaxLength(5000)]
    public string Body { get; set; } = string.Empty;

    public int? ParentCommentId { get; set; }
}

public class UpdateCommentDto
{
    [Required, MaxLength(5000)]
    public string Body { get; set; } = string.Empty;
}
