using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RekhtaBalochi.Controllers.Admin;

/// <summary>
/// Handles image uploads for poets, books, etc.
/// Accepts multipart/form-data, saves the file, returns the public URL.
/// </summary>
[Authorize(Roles = "Admin,SuperAdmin,Editor",
           AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/admin/upload")]
public class AdminUploadController : BaseApiController
{
    private static readonly HashSet<string> _allowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"
    };

    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB (frontend already compresses)
    private readonly IWebHostEnvironment _env;

    public AdminUploadController(IWebHostEnvironment env)
    {
        _env = env;
    }

    // POST /api/admin/upload/image
    // Form field: "file" (the image)
    // Returns: { url: "/images/<guid>.jpg" }
    [HttpPost("image")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadImage(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "No file received." });

        if (!_allowedTypes.Contains(file.ContentType))
            return BadRequest(new { message = "Only JPEG, PNG, WebP and GIF images are accepted." });

        if (file.Length > MaxBytes)
            return BadRequest(new { message = "Image must be smaller than 5 MB." });

        // Determine extension from content-type for safety (ignore client filename ext)
        var ext = file.ContentType.ToLowerInvariant() switch
        {
            "image/png"  => ".png",
            "image/webp" => ".webp",
            "image/gif"  => ".gif",
            _            => ".jpg",
        };

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var folder   = Path.Combine(_env.WebRootPath, "images");
        Directory.CreateDirectory(folder);

        var fullPath = Path.Combine(folder, fileName);
        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream, ct);

        var url = $"/images/{fileName}";
        return OkResponse(new { url });
    }

    // POST /api/admin/upload/pdf
    // Form field: "file" (the PDF)
    // Returns: { url: "/books/<guid>.pdf", fileName: "<original name>", sizeKb: 123 }
    [HttpPost("pdf")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadPdf(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "No file received." });

        var contentType = file.ContentType.ToLowerInvariant();
        if (contentType != "application/pdf" && !file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only PDF files are accepted." });

        const long maxPdfBytes = 50L * 1024 * 1024; // 50 MB
        if (file.Length > maxPdfBytes)
            return BadRequest(new { message = "PDF must be smaller than 50 MB." });

        var fileName = $"{Guid.NewGuid():N}.pdf";
        var folder   = Path.Combine(_env.WebRootPath, "books");
        Directory.CreateDirectory(folder);

        var fullPath = Path.Combine(folder, fileName);
        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream, ct);

        var url = $"/books/{fileName}";
        return OkResponse(new
        {
            url,
            fileName = file.FileName,
            sizeKb   = (int)(file.Length / 1024),
        });
    }
}
