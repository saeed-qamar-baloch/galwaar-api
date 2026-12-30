using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs;
using RekhtaBalochi.DTOs.Content;
using RekhtaBalochi.Models.Enums;
using RekhtaBalochi.Services.Interfaces;
using System.Text;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin,Editor")]
[Route("api/admin/book-import")]
public class AdminBookImportController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    private readonly IContentService      _contentService;

    public AdminBookImportController(
        ApplicationDbContext db,
        IContentService contentService)
    {
        _db             = db;
        _contentService = contentService;
    }

    /// <summary>
    /// POST /api/admin/book-import/parse
    /// Extracts text from a standard (non-InPage) PDF and auto-detects poems.
    /// </summary>
    [HttpPost("parse")]
    [RequestSizeLimit(100 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100 * 1024 * 1024)]
    public IActionResult ParsePdf([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "No file uploaded." });
        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only PDF files are supported." });

        using var ms = new MemoryStream();
        file.CopyTo(ms);
        ms.Position = 0;

        try
        {
            using var reader = new PdfReader(ms);
            using var pdf    = new PdfDocument(reader);

            int totalPages = pdf.GetNumberOfPages();
            var pageTexts  = new List<(int Page, string Text)>();

            for (int i = 1; i <= totalPages; i++)
            {
                var page = pdf.GetPage(i);

                // SimpleTextExtractionStrategy reads characters in PDF content-stream
                // order — correct visual reading order for RTL Nastaleeq PDFs.
                var strategy = new SimpleTextExtractionStrategy();
                string raw   = PdfTextExtractor.GetTextFromPage(page, strategy);

                // NFKC normalisation: converts Arabic Presentation Forms to base Unicode
                // so the browser can apply proper ligature shaping.
                string normalized = raw.Normalize(NormalizationForm.FormKC);

                // Collapse sequences of single Arabic characters split by iText7 back
                // into proper connected words.
                string text = CollapseCharacterSplitLines(normalized);

                pageTexts.Add((i, text));
            }

            var poems = ParsePoems(pageTexts);
            return OkResponse(new ParsePdfResponse
            {
                Poems              = poems,
                TotalPages         = totalPages,
                FileName           = file.FileName,
                TotalPoemsDetected = poems.Count,
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Could not read PDF: {ex.Message}" });
        }
    }

    /// <summary>
    /// POST /api/admin/book-import/save
    /// Bulk-saves extracted poems to the database.
    /// </summary>
    [HttpPost("save")]
    public async Task<IActionResult> SavePoems([FromBody] BulkImportRequest request)
    {
        if (request.Poems == null || request.Poems.Count == 0)
            return BadRequest(new { message = "No poems to import." });

        var errors   = new List<string>();
        int imported = 0, published = 0;

        foreach (var item in request.Poems)
        {
            if (string.IsNullOrWhiteSpace(item.Body))
            {
                errors.Add("Skipped poem with empty body.");
                continue;
            }
            if (item.PoetId <= 0)
            {
                errors.Add($"Skipped \"{item.Title}\": no poet assigned.");
                continue;
            }

            var title        = item.Title?.Trim();
            var titleBalochi = item.TitleInBalochi?.Trim();
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(titleBalochi))
                title = "Untitled";

            try
            {
                var dto = new CreateContentDto
                {
                    Title          = string.IsNullOrWhiteSpace(title) ? "Untitled" : title,
                    TitleInBalochi = string.IsNullOrWhiteSpace(titleBalochi) ? null : titleBalochi,
                    Body           = item.Body.Trim(),
                    ContentType    = ContentType.Poem,
                    PoetId         = item.PoetId,
                    IsPublished    = item.Publish,
                };
                var result = await _contentService.CreateContentAsync(dto, CurrentUserId!);
                if (item.Publish)
                {
                    await _contentService.PublishContentAsync(result.Id);
                    published++;
                }
                imported++;
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to save \"{item.Title}\": {ex.Message}");
            }
        }

        return OkResponse(new BulkImportResult
        {
            Imported  = imported,
            Published = published,
            Errors    = errors,
        }, $"Imported {imported} poem(s) successfully.");
    }

    // ── Arabic character-split repair ─────────────────────────────────────────
    // Nastaleeq PDF fonts often store glyphs at individual positions; iText7
    // inserts a space between each, producing "ش ع ر" instead of "شعر".
    private static string CollapseCharacterSplitLines(string text)
    {
        var lines  = text.Split('\n');
        var result = new StringBuilder(text.Length);
        foreach (var line in lines)
            result.AppendLine(RepairLine(line.Trim()));
        return result.ToString().TrimEnd();
    }

    private static string RepairLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return line;

        var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 4) return line;

        var arabicTokens = tokens.Where(t => t.Any(IsBalochChar)).ToArray();
        if (arabicTokens.Length < 4) return line;

        int shortCount = arabicTokens.Count(t => t.Length == 1);
        if ((double)shortCount / arabicTokens.Length < 0.6) return line;

        var sb      = new StringBuilder();
        var wordBuf = new StringBuilder();

        void FlushWord()
        {
            if (wordBuf.Length == 0) return;
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(wordBuf);
            wordBuf.Clear();
        }

        foreach (var token in tokens)
        {
            bool isArabic = token.Any(IsBalochChar);
            if (isArabic)
            {
                if (token.Length > 2 && wordBuf.Length > 0) FlushWord();
                wordBuf.Append(token);
            }
            else
            {
                FlushWord();
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(token);
            }
        }
        FlushWord();
        return sb.ToString();
    }

    // ── Poem detection ────────────────────────────────────────────────────────
    private static List<ExtractedPoem> ParsePoems(List<(int Page, string Text)> pageTexts)
    {
        // 1. Flatten all lines
        var allLines = new List<(int Page, string Line)>();
        foreach (var (page, text) in pageTexts)
            foreach (var raw in text.Split('\n'))
                allLines.Add((page, raw.Trim()));

        // 2. Detect repeated headers/footers (appear on >= 25% of pages)
        int totalPages = pageTexts.Count;
        var freq = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (_, line) in allLines.Where(l => !string.IsNullOrWhiteSpace(l.Line)))
            freq[line] = freq.GetValueOrDefault(line) + 1;

        var headerFooters = freq
            .Where(kv => kv.Value >= Math.Max(3, totalPages * 0.25))
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.Ordinal);

        // 3. Clean lines
        var cleaned = allLines
            .Select(e => (e.Page, Line: FilterLine(e.Line, headerFooters)))
            .ToList();

        // 4. Group into blocks separated by blank lines / decorative separators
        var blocks  = new List<(int Page, List<string> Lines)>();
        var current = new List<string>();
        int curPage = 1;

        foreach (var (page, line) in cleaned)
        {
            if (string.IsNullOrWhiteSpace(line) || IsDecorativeSeparator(line))
            {
                if (current.Count > 0)
                {
                    blocks.Add((curPage, new List<string>(current)));
                    current.Clear();
                }
            }
            else
            {
                if (current.Count == 0) curPage = page;
                current.Add(line);
            }
        }
        if (current.Count > 0)
            blocks.Add((curPage, current));

        // 5. Merge orphan title blocks (single Balochi line → title of next block)
        var merged = new List<(int Page, List<string> Lines)>();
        for (int i = 0; i < blocks.Count; i++)
        {
            var (page, lines) = blocks[i];
            bool isSingleBalochi = lines.Count == 1 && IsBalochScript(lines[0]);
            bool nextExists      = i + 1 < blocks.Count;

            if (isSingleBalochi && nextExists)
            {
                var combo = new List<string>(lines);
                combo.AddRange(blocks[i + 1].Lines);
                merged.Add((page, combo));
                i++;
            }
            else
            {
                merged.Add((page, lines));
            }
        }

        // 6. Convert to ExtractedPoem
        var poems = new List<ExtractedPoem>();
        foreach (var (page, lines) in merged)
        {
            if (IsLikelyNonPoem(lines)) continue;

            DetectTitleAndBody(lines,
                out var titleLatin,
                out var titleBalochi,
                out var bodyLines);

            if (bodyLines.Count == 0) continue;

            poems.Add(new ExtractedPoem
            {
                Title          = titleLatin,
                TitleInBalochi = titleBalochi,
                Body           = string.Join("\n", bodyLines),
                PageNumber     = page,
            });
        }
        return poems;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string FilterLine(string line, HashSet<string> headerFooters)
    {
        if (string.IsNullOrWhiteSpace(line)) return string.Empty;
        if (headerFooters.Contains(line))    return string.Empty;
        if (IsPageNumber(line))              return string.Empty;
        return line;
    }

    private static bool IsPageNumber(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return true;
        var t = line.Trim();
        if (t.Length > 8) return false;
        return t.All(c =>
            char.IsAsciiDigit(c)
            || (c >= '٠' && c <= '٩')
            || (c >= '۰' && c <= '۹')
            || c == '-' || c == '.' || c == ' ' || c == '|' || c == '–');
    }

    private static bool IsDecorativeSeparator(string line)
    {
        if (line.Length < 2) return false;
        var core     = line.Replace(" ", "");
        var distinct = core.Distinct().ToArray();
        if (distinct.Length <= 2 && core.Length >= 3)
        {
            var ch = distinct[0];
            if (ch == '-' || ch == '*' || ch == '~' || ch == '_' || ch == '='
                || ch == '•' || ch == '◦' || ch == '✦'
                || ch == '★' || ch == '☆'
                || ch == '۔' || ch == '؟' || ch == '،')
                return true;
        }
        return false;
    }

    private static void DetectTitleAndBody(
        List<string> lines,
        out string titleLatin,
        out string titleBalochi,
        out List<string> bodyLines)
    {
        titleLatin   = string.Empty;
        titleBalochi = string.Empty;

        var candidate = lines[0];
        if (IsBalochScript(candidate)) titleBalochi = candidate;
        else                           titleLatin   = candidate;

        bodyLines = lines.Count > 1 ? lines.Skip(1).ToList() : lines.ToList();
    }

    private static bool IsLikelyNonPoem(List<string> lines)
    {
        if (lines.Count < 1) return true;
        if (lines.Count == 1 && !IsBalochScript(lines[0])) return true;
        if (lines.All(l => l.Length <= 5)) return true;

        int endsDigit = lines.Count(l =>
        {
            if (l.Length == 0) return false;
            var c = l[^1];
            return char.IsAsciiDigit(c)
                || (c >= '٠' && c <= '٩')
                || (c >= '۰' && c <= '۹');
        });
        if (endsDigit > lines.Count * 0.6 && lines.Count >= 4) return true;
        if (lines.All(l => l.All(c => c < 128)) && !lines.Any(l => IsBalochScript(l)))
            return true;

        return false;
    }

    private static bool IsBalochScript(string text)
        => !string.IsNullOrWhiteSpace(text) && text.Any(IsBalochChar);

    private static bool IsBalochChar(char c)
        => (c >= '؀' && c <= 'ۿ')
        || (c >= 'ݐ' && c <= 'ݿ')
        || (c >= 'ﭐ' && c <= '﷿')
        || (c >= 'ﹰ' && c <= '﻿');
}
