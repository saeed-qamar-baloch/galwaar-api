using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Moderator")]
[Route("api/admin/comments")]
public class AdminCommentsController : BaseApiController
{
    private readonly ICommentService _commentService;
    private readonly ApplicationDbContext _db;

    public AdminCommentsController(ICommentService commentService, ApplicationDbContext db)
    {
        _commentService = commentService;
        _db = db;
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.Comments
            .Include(c => c.User)
            .Include(c => c.Content)
            .Where(c => c.IsActive && !c.IsApproved)
            .OrderByDescending(c => c.CreatedAt);

        var total = await query.CountAsync();
        var comments = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id, c.Body, c.CreatedAt,
                User = new { c.User.Id, c.User.UserName, c.User.Email },
                Content = new { c.Content.Id, c.Content.Title, c.Content.Slug }
            })
            .ToListAsync();

        return OkResponse(new { data = comments, total, page, pageSize });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool? isApproved = null)
    {
        var query = _db.Comments
            .Include(c => c.User)
            .Include(c => c.Content)
            .Where(c => c.IsActive);

        if (isApproved.HasValue)
            query = query.Where(c => c.IsApproved == isApproved.Value);

        var total = await query.CountAsync();
        var comments = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id, c.Body, c.IsApproved, c.CreatedAt,
                User = new { c.User.Id, c.User.UserName },
                Content = new { c.Content.Id, c.Content.Title, c.Content.Slug }
            })
            .ToListAsync();

        return OkResponse(new { data = comments, total, page, pageSize });
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        await _commentService.ApproveCommentAsync(id);
        return OkResponse<object?>(null, "Comment approved.");
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        await _commentService.RejectCommentAsync(id);
        return OkResponse<object?>(null, "Comment rejected.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _commentService.DeleteCommentAsync(id, CurrentUserId!, isAdmin: true);
        return OkResponse<object?>(null, "Comment deleted.");
    }
}
