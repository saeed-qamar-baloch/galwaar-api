using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Book;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/books")]
public class AdminBooksController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly IAdminService _adminService;

    public AdminBooksController(ApplicationDbContext db, IAdminService adminService)
    {
        _db = db;
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
    {
        var query = _db.Books.Include(b => b.Poet).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(term) || b.Poet.Name.ToLower().Contains(term));
        }
        var total = await query.CountAsync();
        var books = await query.OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new {
                b.Id, b.Title, b.TitleInBalochi, b.TitleInUrdu,
                b.Slug, b.CoverImage, b.PublishedYear, b.Publisher,
                b.ISBN, b.PageCount, b.Language, b.DownloadUrl,
                b.IsFeatured, b.IsActive, b.CreatedAt,
                PoetId   = b.PoetId,
                PoetName = b.Poet != null ? b.Poet.Name : null,
            })
            .ToListAsync();
        return OkResponse(new { data = books, total, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var book = await _db.Books.Include(b => b.Poet)
            .Include(b => b.BookContents.OrderBy(bc => bc.SortOrder)).ThenInclude(bc => bc.Content)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (book == null) return NotFound();
        return OkResponse(book);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookDto dto)
    {
        var slugs = await _db.Books.Select(b => b.Slug).ToListAsync();
        var book = new Book
        {
            Title = dto.Title,
            TitleInBalochi = dto.TitleInBalochi,
            TitleInUrdu = dto.TitleInUrdu,
            Description = dto.Description,
            DescriptionInBalochi = dto.DescriptionInBalochi,
            CoverImage = dto.CoverImage,
            PublishedYear = dto.PublishedYear,
            Publisher = dto.Publisher,
            ISBN = dto.ISBN,
            PageCount = dto.PageCount,
            Language = dto.Language,
            DownloadUrl = dto.DownloadUrl,
            PoetId = dto.PoetId,
            IsActive = dto.IsActive,
            IsFeatured = dto.IsFeatured,
            Slug = SlugHelper.GenerateUniqueSlug(dto.Title, slugs),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Create, "Book",
            book.Id.ToString(), $"Created: {book.Title}");
        return OkResponse(book, "Book created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateBookDto dto)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();

        if (!string.Equals(book.Title, dto.Title, StringComparison.OrdinalIgnoreCase))
        {
            var slugs = await _db.Books.Where(b => b.Id != id).Select(b => b.Slug).ToListAsync();
            book.Slug = SlugHelper.GenerateUniqueSlug(dto.Title, slugs);
        }

        book.Title = dto.Title;
        book.TitleInBalochi = dto.TitleInBalochi;
        book.TitleInUrdu = dto.TitleInUrdu;
        book.Description = dto.Description;
        book.DescriptionInBalochi = dto.DescriptionInBalochi;
        book.CoverImage = dto.CoverImage;
        book.PublishedYear = dto.PublishedYear;
        book.Publisher = dto.Publisher;
        book.ISBN = dto.ISBN;
        book.PageCount = dto.PageCount;
        book.Language = dto.Language;
        book.DownloadUrl = dto.DownloadUrl;
        book.PoetId = dto.PoetId;
        book.IsActive = dto.IsActive;
        book.IsFeatured = dto.IsFeatured;
        book.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Update, "Book",
            id.ToString(), $"Updated: {book.Title}");
        return OkResponse(book, "Book updated.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        book.IsActive = false;
        await _db.SaveChangesAsync();
        await _adminService.LogActionAsync(CurrentUserId!, AdminLogAction.Delete, "Book", id.ToString(), null);
        return OkResponse<object?>(null, "Book deleted.");
    }

    [HttpPost("{bookId:int}/contents/{contentId:int}")]
    public async Task<IActionResult> AddContent(int bookId, int contentId, [FromQuery] int sortOrder = 0, [FromQuery] string? chapterTitle = null)
    {
        var exists = await _db.BookContents.AnyAsync(bc => bc.BookId == bookId && bc.ContentId == contentId);
        if (!exists)
        {
            _db.BookContents.Add(new BookContent { BookId = bookId, ContentId = contentId, SortOrder = sortOrder, ChapterTitle = chapterTitle });
            await _db.SaveChangesAsync();
        }
        return OkResponse<object?>(null, "Content added to book.");
    }

    [HttpDelete("{bookId:int}/contents/{contentId:int}")]
    public async Task<IActionResult> RemoveContent(int bookId, int contentId)
    {
        var entry = await _db.BookContents.FirstOrDefaultAsync(bc => bc.BookId == bookId && bc.ContentId == contentId);
        if (entry != null)
        {
            _db.BookContents.Remove(entry);
            await _db.SaveChangesAsync();
        }
        return OkResponse<object?>(null, "Content removed from book.");
    }
}
