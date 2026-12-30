using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.Comment;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers;

public class CommentsController : BaseApiController
{
    private readonly ICommentService _commentService;

    public CommentsController(ICommentService commentService) => _commentService = commentService;

    /// <summary>Get approved comments for a piece of content (threaded).</summary>
    [HttpGet("content/{contentId:int}")]
    public async Task<IActionResult> GetComments(int contentId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _commentService.GetContentCommentsAsync(contentId, page, pageSize, CurrentUserId);
        return OkResponse(result);
    }

    /// <summary>Post a comment on a piece of content. Requires authentication.</summary>
    [HttpPost("content/{contentId:int}")]
    [Authorize]
    public async Task<IActionResult> AddComment(int contentId, [FromBody] CreateCommentDto dto)
    {
        var result = await _commentService.AddCommentAsync(contentId, CurrentUserId!, dto);
        return OkResponse(result, "Comment posted.");
    }

    /// <summary>Edit your own comment.</summary>
    [HttpPut("{commentId:int}")]
    [Authorize]
    public async Task<IActionResult> UpdateComment(int commentId, [FromBody] UpdateCommentDto dto)
    {
        var result = await _commentService.UpdateCommentAsync(commentId, CurrentUserId!, dto);
        return OkResponse(result, "Comment updated.");
    }

    /// <summary>Delete your own comment.</summary>
    [HttpDelete("{commentId:int}")]
    [Authorize]
    public async Task<IActionResult> DeleteComment(int commentId)
    {
        await _commentService.DeleteCommentAsync(commentId, CurrentUserId!);
        return OkResponse<object?>(null, "Comment deleted.");
    }
}
