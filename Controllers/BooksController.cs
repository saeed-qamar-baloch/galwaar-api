using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Data;

namespace RekhtaBalochi.Controllers;

public class BooksController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public BooksController(ApplicationDbContext db) => _db = db;

    /// <summary>Get all active books (paginated).</summary>
    [HttpGet]
    public async Task<IActionResult> GetBooks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? poetId = null,
        [FromQuery] bool? isFeatured = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] bool sortDescending = true)
    {
        var query = _db.Books
            .Include(b => b.Poet)
            .Where(b => b.IsActive);

        if (poetId.HasValue) query = query.Where(b => b.PoetId == poetId.Value);
        if (isFeatured.HasValue) query = query.Where(b => b.IsFeatured == isFeatured.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(term) ||
                (b.TitleInBalochi != null && b.TitleInBalochi.ToLower().Contains(term)) ||
                b.Poet.Name.ToLower().Contains(term));
        }

        // Sorting
        query = sortBy?.ToLower() switch
        {
            "title"     => sortDescending ? query.OrderByDescending(b => b.Title)        : query.OrderBy(b => b.Title),
            "year"      => sortDescending ? query.OrderByDescending(b => b.PublishedYear) : query.OrderBy(b => b.PublishedYear),
            _           => sortDescending ? query.OrderByDescending(b => b.CreatedAt)    : query.OrderBy(b => b.CreatedAt),
        };

        var total = await query.CountAsync();
        var books = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.Id, b.Title, b.TitleInBalochi, b.Slug, b.CoverImage,
                b.PublishedYear, b.Publisher, b.IsFeatured, b.ViewCount,
                Poet = new { b.Poet.Id, b.Poet.Name, b.Poet.Slug, b.Poet.ProfilePicture }
            })
            .ToListAsync();

        return OkResponse(new { data = books, total, page, pageSize, totalPages = (int)Math.Ceiling((double)total / pageSize) });
    }

    /// <summary>Get a book by slug with its contents.</summary>
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var book = await _db.Books
            .Include(b => b.Poet)
            .Include(b => b.BookContents.OrderBy(bc => bc.SortOrder))
                .ThenInclude(bc => bc.Content)
            .FirstOrDefaultAsync(b => b.Slug == slug && b.IsActive);

        if (book == null) return NotFound(new { message = "Book not found." });

        book.ViewCount++;
        await _db.SaveChangesAsync();

        // Project to a plain shape — returning the entity directly causes
        // circular-reference errors because Poet ↔ Book navigation cycles.
        return OkResponse(new
        {
            book.Id,
            book.Title,
            book.TitleInBalochi,
            book.TitleInUrdu,
            book.Slug,
            book.Description,
            book.DescriptionInBalochi,
            book.CoverImage,
            book.PublishedYear,
            book.Publisher,
            book.ISBN,
            book.PageCount,
            book.Language,
            book.DownloadUrl,
            book.IsFeatured,
            book.ViewCount,
            book.DownloadCount,
            book.CreatedAt,
            Poet = book.Poet == null ? null : new
            {
                book.Poet.Id,
                book.Poet.Name,
                book.Poet.Slug,
                book.Poet.ProfilePicture,
            },
            Contents = book.BookContents.Select(bc => new
            {
                bc.SortOrder,
                bc.Content.Id,
                bc.Content.Title,
                bc.Content.TitleInBalochi,
                bc.Content.Slug,
                bc.Content.ContentType,
            }),
        });
    }

    /// <summary>Get featured books.</summary>
    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured([FromQuery] int count = 10)
    {
        var books = await _db.Books
            .Include(b => b.Poet)
            .Where(b => b.IsActive && b.IsFeatured)
            .OrderByDescending(b => b.ViewCount)
            .Take(count)
            .Select(b => new
            {
                b.Id, b.Title, b.TitleInBalochi, b.Slug, b.CoverImage, b.PublishedYear,
                Poet = new { b.Poet.Id, b.Poet.Name, b.Poet.Slug }
            })
            .ToListAsync();

        return OkResponse(books);
    }
}
