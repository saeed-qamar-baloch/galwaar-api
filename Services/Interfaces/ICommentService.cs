using RekhtaBalochi.DTOs.Comment;
using RekhtaBalochi.DTOs.Common;

namespace RekhtaBalochi.Services.Interfaces;

public interface ICommentService
{
    Task<PagedResponseDto<CommentDto>> GetContentCommentsAsync(int contentId, int page, int pageSize, string? currentUserId = null);
    Task<CommentDto> AddCommentAsync(int contentId, string userId, CreateCommentDto dto);
    Task<CommentDto> UpdateCommentAsync(int commentId, string userId, UpdateCommentDto dto);
    Task DeleteCommentAsync(int commentId, string userId, bool isAdmin = false);
    Task ApproveCommentAsync(int commentId);
    Task RejectCommentAsync(int commentId);
}
