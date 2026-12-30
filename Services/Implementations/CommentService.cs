using AutoMapper;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.DTOs.Comment;
using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly INotificationService _notifications;

    public CommentService(IUnitOfWork uow, IMapper mapper, INotificationService notifications)
    {
        _uow = uow;
        _mapper = mapper;
        _notifications = notifications;
    }

    public async Task<PagedResponseDto<CommentDto>> GetContentCommentsAsync(
        int contentId, int page, int pageSize, string? currentUserId = null)
    {
        var query = _uow.Comments.Query()
            .Include(c => c.User)
            .Include(c => c.Replies.Where(r => r.IsActive && r.IsApproved))
                .ThenInclude(r => r.User)
            .Where(c => c.ContentId == contentId
                     && c.IsActive
                     && c.IsApproved
                     && c.ParentCommentId == null)
            .OrderByDescending(c => c.CreatedAt);

        var total = await query.CountAsync();
        var comments = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var dtos = comments.Select(c =>
        {
            var dto = _mapper.Map<CommentDto>(c);
            dto.IsCurrentUserOwner = c.UserId == currentUserId;
            return dto;
        });

        return new PagedResponseDto<CommentDto>
        {
            Data = dtos,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<CommentDto> AddCommentAsync(int contentId, string userId, CreateCommentDto dto)
    {
        var content = await _uow.Contents.GetByIdAsync(contentId)
            ?? throw new KeyNotFoundException($"Content {contentId} not found.");

        // Validate parent comment exists if replying
        if (dto.ParentCommentId.HasValue)
        {
            var parent = await _uow.Comments.GetByIdAsync(dto.ParentCommentId.Value)
                ?? throw new KeyNotFoundException("Parent comment not found.");

            if (parent.ContentId != contentId)
                throw new InvalidOperationException("Parent comment does not belong to this content.");
        }

        var comment = new Comment
        {
            Body = dto.Body,
            ContentId = contentId,
            UserId = userId,
            ParentCommentId = dto.ParentCommentId,
            IsApproved = true, // Auto-approve; change to false for moderation
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _uow.Comments.AddAsync(comment);

        content.CommentCount++;
        _uow.Contents.Update(content);

        await _uow.SaveChangesAsync();

        // Fire-and-forget notification
        _ = _notifications.NotifyNewCommentAsync(contentId, userId, comment.Id);

        // Reload with user
        var saved = await _uow.Comments.Query()
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == comment.Id);

        return _mapper.Map<CommentDto>(saved!);
    }

    public async Task<CommentDto> UpdateCommentAsync(int commentId, string userId, UpdateCommentDto dto)
    {
        var comment = await _uow.Comments.Query()
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == commentId)
            ?? throw new KeyNotFoundException($"Comment {commentId} not found.");

        if (comment.UserId != userId)
            throw new UnauthorizedAccessException("You can only edit your own comments.");

        comment.Body = dto.Body;
        comment.UpdatedAt = DateTime.UtcNow;
        _uow.Comments.Update(comment);
        await _uow.SaveChangesAsync();

        return _mapper.Map<CommentDto>(comment);
    }

    public async Task DeleteCommentAsync(int commentId, string userId, bool isAdmin = false)
    {
        var comment = await _uow.Comments.GetByIdAsync(commentId)
            ?? throw new KeyNotFoundException($"Comment {commentId} not found.");

        if (!isAdmin && comment.UserId != userId)
            throw new UnauthorizedAccessException("You can only delete your own comments.");

        comment.IsActive = false;
        comment.UpdatedAt = DateTime.UtcNow;
        _uow.Comments.Update(comment);

        var content = await _uow.Contents.GetByIdAsync(comment.ContentId);
        if (content != null && content.CommentCount > 0)
        {
            content.CommentCount--;
            _uow.Contents.Update(content);
        }

        await _uow.SaveChangesAsync();
    }

    public async Task ApproveCommentAsync(int commentId)
    {
        var comment = await _uow.Comments.GetByIdAsync(commentId)
            ?? throw new KeyNotFoundException($"Comment {commentId} not found.");

        comment.IsApproved = true;
        comment.UpdatedAt = DateTime.UtcNow;
        _uow.Comments.Update(comment);
        await _uow.SaveChangesAsync();
    }

    public async Task RejectCommentAsync(int commentId)
    {
        var comment = await _uow.Comments.GetByIdAsync(commentId)
            ?? throw new KeyNotFoundException($"Comment {commentId} not found.");

        comment.IsApproved = false;
        comment.IsActive = false;
        comment.UpdatedAt = DateTime.UtcNow;
        _uow.Comments.Update(comment);
        await _uow.SaveChangesAsync();
    }
}
