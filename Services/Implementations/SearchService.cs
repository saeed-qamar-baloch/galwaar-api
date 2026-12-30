using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

/// <summary>
/// Full-text search service with multi-token matching and Levenshtein fuzzy tolerance.
///
/// Database strategy (SQL Server, no FTS extensions required):
///   1. Tokenise the query and expand to "broad tokens" (original + prefix variants).
///   2. For each broad token, issue a lightweight ID-only query using LIKE '%token%'.
///   3. Collect unique IDs, then load full entities with .Include() in a single query.
///   4. Score all candidates in memory: exact → substring → fuzzy word match.
///   5. Return results ranked by relevance score, with excerpts and field tags.
///
/// Fuzzy tolerance:
///   Tokens ≥ 5 chars  →  Levenshtein ≤ 2 (handles most typos)
///   Tokens 3–4 chars  →  Levenshtein ≤ 1
///   Shorter tokens    →  exact / substring only
/// </summary>
public class SearchService : ISearchService
{
    private readonly IUnitOfWork _uow;

    public SearchService(IUnitOfWork uow) => _uow = uow;

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<SearchResultDto> SearchAsync(string query, int page = 1, int pageSize = 20)
    {
        var sw = Stopwatch.StartNew();

        if (string.IsNullOrWhiteSpace(query))
            return new SearchResultDto { Query = query };

        var tokens = Tokenise(query);
        if (tokens.Length == 0)
            return new SearchResultDto { Query = query };

        var fullQuery = query.ToLower().Trim();

        // ── 1. Fetch broad candidates from DB ────────────────────────────────
        var broadTokens = BuildBroadTokens(tokens);
        var (contents, poets, books) = await FetchCandidatesAsync(broadTokens);

        // ── 2. Score in memory ───────────────────────────────────────────────
        var scoredContents = contents
            .Select(c => (c, score: ScoreContent(c, tokens, fullQuery)))
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score)
            .ToList();

        var scoredPoets = poets
            .Select(p => (p, score: ScorePoet(p, tokens, fullQuery)))
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score)
            .ToList();

        var scoredBooks = books
            .Select(b => (b, score: ScoreBook(b, tokens, fullQuery)))
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score)
            .ToList();

        // ── 3. Map to hit DTOs ───────────────────────────────────────────────
        int skip = (page - 1) * pageSize;

        var contentHits = scoredContents
            .Skip(skip).Take(pageSize)
            .Select(x =>
            {
                var h = ToContentHit(x.c, tokens);
                h.Score = x.score;
                return h;
            }).ToList();

        var poetHits = scoredPoets
            .Take(10)
            .Select(x =>
            {
                var h = ToPoetHit(x.p, tokens);
                h.Score = x.score;
                return h;
            }).ToList();

        var bookHits = scoredBooks
            .Take(8)
            .Select(x =>
            {
                var h = ToBookHit(x.b);
                h.Score = x.score;
                return h;
            }).ToList();

        int total = scoredContents.Count + scoredPoets.Count + scoredBooks.Count;

        // ── 4. "Did you mean?" ────────────────────────────────────────────────
        string? suggested = null;
        if (total < 3)
            suggested = FindSuggestion(contents, poets, tokens);

        sw.Stop();

        return new SearchResultDto
        {
            Query          = query,
            TotalResults   = total,
            TookMs         = (int)sw.ElapsedMilliseconds,
            SuggestedQuery = suggested,
            Contents       = contentHits,
            Poets          = poetHits,
            Books          = bookHits,
        };
    }

    // ── DB candidate fetching ─────────────────────────────────────────────────
    // Strategy: collect IDs with lightweight queries (no Include), then load
    // full entities by ID in a single Include query. This avoids EF Core's
    // limitation where Include navigation properties are dropped across UNION.

    private async Task<(List<Content> contents, List<Poet> poets, List<Book> books)>
        FetchCandidatesAsync(string[] broadTokens)
    {
        // NOTE: EF Core DbContext is NOT thread-safe — all queries must run sequentially.
        // Do NOT use Task.WhenAll here; it would start concurrent operations on the same context.

        var contentIds = await FetchContentIdsAsync(broadTokens);
        var poetIds    = await FetchPoetIdsAsync(broadTokens);
        var bookIds    = await FetchBookIdsAsync(broadTokens);

        // Load full entities with navigation properties (sequential, same context)
        var contents = contentIds.Count > 0
            ? await _uow.Contents.Query()
                .Include(c => c.Poet)
                .Where(c => contentIds.Contains(c.Id))
                .ToListAsync()
            : new List<Content>();

        var poets = poetIds.Count > 0
            ? await _uow.Poets.Query()
                .Where(p => poetIds.Contains(p.Id))
                .ToListAsync()
            : new List<Poet>();

        var books = bookIds.Count > 0
            ? await _uow.Books.Query()
                .Include(b => b.Poet)
                .Where(b => bookIds.Contains(b.Id))
                .ToListAsync()
            : new List<Book>();

        return (contents, poets, books);
    }

    private async Task<HashSet<int>> FetchContentIdsAsync(string[] broadTokens)
    {
        var ids = new HashSet<int>();
        foreach (var tok in broadTokens)
        {
            if (ids.Count >= 300) break;
            var captured = tok;
            var batch = await _uow.Contents.Query()
                .Where(c => c.IsActive && c.IsPublished)
                .Where(c =>
                    c.Title.ToLower().Contains(captured) ||
                    (c.TitleInBalochi != null && c.TitleInBalochi.Contains(captured)) ||
                    c.Body.ToLower().Contains(captured) ||
                    (c.BodyTransliteration != null && c.BodyTransliteration.ToLower().Contains(captured)) ||
                    c.Poet.Name.ToLower().Contains(captured) ||
                    (c.Poet.NameInBalochi != null && c.Poet.NameInBalochi.Contains(captured)))
                .Select(c => c.Id)
                .Take(100)
                .ToListAsync();
            ids.UnionWith(batch);
        }
        return ids;
    }

    private async Task<HashSet<int>> FetchPoetIdsAsync(string[] broadTokens)
    {
        var ids = new HashSet<int>();
        foreach (var tok in broadTokens)
        {
            if (ids.Count >= 50) break;
            var captured = tok;
            var batch = await _uow.Poets.Query()
                .Where(p => p.IsActive)
                .Where(p =>
                    p.Name.ToLower().Contains(captured) ||
                    (p.NameInBalochi != null && p.NameInBalochi.Contains(captured)) ||
                    (p.NameInUrdu    != null && p.NameInUrdu.Contains(captured)) ||
                    (p.BirthPlace    != null && p.BirthPlace.ToLower().Contains(captured)) ||
                    (p.Bio           != null && p.Bio.ToLower().Contains(captured)))
                .Select(p => p.Id)
                .Take(20)
                .ToListAsync();
            ids.UnionWith(batch);
        }
        return ids;
    }

    private async Task<HashSet<int>> FetchBookIdsAsync(string[] broadTokens)
    {
        var ids = new HashSet<int>();
        foreach (var tok in broadTokens)
        {
            if (ids.Count >= 50) break;
            var captured = tok;
            var batch = await _uow.Books.Query()
                .Where(b => b.IsActive)
                .Where(b =>
                    b.Title.ToLower().Contains(captured) ||
                    (b.TitleInBalochi != null && b.TitleInBalochi.Contains(captured)) ||
                    (b.Description    != null && b.Description.ToLower().Contains(captured)) ||
                    b.Poet.Name.ToLower().Contains(captured))
                .Select(b => b.Id)
                .Take(20)
                .ToListAsync();
            ids.UnionWith(batch);
        }
        return ids;
    }

    // ── Broad token expansion ─────────────────────────────────────────────────
    // Adds prefix variants so that trailing-character typos (e.g. "Gul Khane" → "Gul Khan")
    // are still found by the DB LIKE query.

    private static string[] BuildBroadTokens(string[] tokens) =>
        tokens
            .SelectMany(t => t.Length >= 5
                ? new[] { t, t[..^1], t[..^2] }   // "baloch" → ["baloch", "baloc", "balo"]
                : t.Length == 4
                    ? new[] { t, t[..^1] }          // "shah" → ["shah", "sha"]
                    : new[] { t })
            .Distinct()
            .ToArray();

    // ── Scoring ───────────────────────────────────────────────────────────────

    private static double ScoreContent(Content c, string[] tokens, string fullQuery)
    {
        double score = 0;
        var titleLo = c.Title.ToLower();
        var bodyLo  = c.Body.ToLower();
        var transLo = (c.BodyTransliteration ?? "").ToLower();
        var poetLo  = c.Poet.Name.ToLower();

        // Full phrase match in title
        if (titleLo == fullQuery)              score += 130;
        else if (titleLo.Contains(fullQuery))  score += 85;

        foreach (var token in tokens)
        {
            int tol = token.Length >= 5 ? 2 : token.Length >= 3 ? 1 : 0;

            // Title: highest weight
            if (ContainsWholeWord(titleLo, token))                          score += 55;
            else if (titleLo.Contains(token))                               score += 32;
            else if (tol > 0 && FuzzyWordMatch(titleLo, token, tol))       score += 20;

            // Poet name
            if (ContainsWholeWord(poetLo, token))                           score += 48;
            else if (poetLo.Contains(token))                                score += 28;
            else if (tol > 0 && FuzzyWordMatch(poetLo, token, tol))        score += 16;

            // Body (exact substring → fuzzy on first 100 words)
            if (bodyLo.Contains(token))                                     score += 14;
            else if (tol > 0 && FuzzyWordMatch(bodyLo, token, tol, 100))   score += 7;

            // Roman transliteration
            if (transLo.Contains(token))                                    score += 14;
            else if (tol > 0 && FuzzyWordMatch(transLo, token, tol, 100))  score += 7;

            // Balochi title (script match)
            if (c.TitleInBalochi != null && c.TitleInBalochi.Contains(token)) score += 35;
        }

        // Logarithmic popularity boost (doesn't override relevance)
        score += Math.Log10(c.ViewCount + 2) * 3;
        score += Math.Log10(c.LikeCount + 2) * 2;

        return score;
    }

    private static double ScorePoet(Poet p, string[] tokens, string fullQuery)
    {
        double score = 0;
        var nameLo = p.Name.ToLower();

        if (nameLo == fullQuery)              score += 130;
        else if (nameLo.Contains(fullQuery))  score += 85;

        foreach (var token in tokens)
        {
            int tol = token.Length >= 5 ? 2 : token.Length >= 3 ? 1 : 0;

            if (ContainsWholeWord(nameLo, token))                     score += 60;
            else if (nameLo.Contains(token))                          score += 38;
            else if (tol > 0 && FuzzyWordMatch(nameLo, token, tol))  score += 22;

            if (p.NameInBalochi != null && p.NameInBalochi.Contains(token)) score += 38;
            if (p.BirthPlace != null && p.BirthPlace.ToLower().Contains(token)) score += 10;
            if (p.Bio != null && p.Bio.ToLower().Contains(token))    score += 5;
        }

        score += Math.Log10(p.FollowerCount + 2) * 2;
        score += Math.Log10(p.ContentCount  + 2) * 1.5;

        return score;
    }

    private static double ScoreBook(Book b, string[] tokens, string fullQuery)
    {
        double score = 0;
        var titleLo = b.Title.ToLower();
        var poetLo  = b.Poet.Name.ToLower();

        if (titleLo == fullQuery)             score += 110;
        else if (titleLo.Contains(fullQuery)) score += 70;

        foreach (var token in tokens)
        {
            int tol = token.Length >= 5 ? 2 : token.Length >= 3 ? 1 : 0;

            if (ContainsWholeWord(titleLo, token))                          score += 48;
            else if (titleLo.Contains(token))                               score += 28;
            else if (tol > 0 && FuzzyWordMatch(titleLo, token, tol))       score += 16;

            if (ContainsWholeWord(poetLo, token))                           score += 38;
            else if (poetLo.Contains(token))                                score += 22;
        }

        score += Math.Log10(b.ViewCount + 2) * 2;
        return score;
    }

    // ── "Did you mean?" ───────────────────────────────────────────────────────
    // When the search returns < 3 results, scan candidates with relaxed
    // Levenshtein tolerance and suggest the closest matching title/name.

    private static string? FindSuggestion(List<Content> contents, List<Poet> poets, string[] tokens)
    {
        double best = 0;
        string? suggestion = null;

        foreach (var c in contents.Take(150))
        {
            var s = RelaxedScore(c.Title, tokens);
            if (s > best) { best = s; suggestion = c.Title; }
        }
        foreach (var p in poets.Take(30))
        {
            var s = RelaxedScore(p.Name, tokens);
            if (s > best) { best = s; suggestion = p.Name; }
        }

        // Only suggest if there's a meaningful fuzzy match
        return best >= 15 ? suggestion : null;
    }

    private static double RelaxedScore(string field, string[] tokens)
    {
        double score = 0;
        var lo = field.ToLower();
        foreach (var token in tokens)
            if (FuzzyWordMatch(lo, token, maxDistance: 3))
                score += 20;
        return score;
    }

    // ── Entity → Hit mappers ──────────────────────────────────────────────────

    private static SearchContentHit ToContentHit(Content c, string[] tokens)
    {
        // Determine the highest-value matched field for the badge
        var titleLo = c.Title.ToLower();
        var poetLo  = c.Poet.Name.ToLower();
        var bodyLo  = c.Body.ToLower();
        var transLo = (c.BodyTransliteration ?? "").ToLower();

        string matchedField;
        if (tokens.Any(t => ContainsWholeWord(titleLo, t) || titleLo.Contains(t) || FuzzyWordMatch(titleLo, t, 2)))
            matchedField = "title";
        else if (tokens.Any(t => ContainsWholeWord(poetLo, t) || poetLo.Contains(t) || FuzzyWordMatch(poetLo, t, 2)))
            matchedField = "poetName";
        else if (tokens.Any(t => transLo.Contains(t)))
            matchedField = "transliteration";
        else
            matchedField = "body";

        // Extract an excerpt only when the body/transliteration was matched
        string? excerpt = null;
        if (matchedField is "body" or "transliteration")
        {
            var src = !string.IsNullOrEmpty(c.BodyTransliteration) ? c.BodyTransliteration : c.Body;
            excerpt = ExtractExcerpt(src, tokens);
        }

        return new SearchContentHit
        {
            Id             = c.Id,
            Title          = c.Title,
            TitleInBalochi = c.TitleInBalochi,
            Slug           = c.Slug,
            FeaturedImage  = c.FeaturedImage,
            ContentType    = c.ContentType.ToString(),
            LikeCount      = c.LikeCount,
            ViewCount      = c.ViewCount,
            PoetName       = c.Poet.Name,
            PoetSlug       = c.Poet.Slug,
            PoetPicture    = c.Poet.ProfilePicture,
            Excerpt        = excerpt,
            MatchedField   = matchedField,
        };
    }

    private static SearchPoetHit ToPoetHit(Poet p, string[] tokens)
    {
        var nameLo = p.Name.ToLower();
        string matchedField = tokens.Any(t => nameLo.Contains(t) || FuzzyWordMatch(nameLo, t, 2))
            ? "name" : "bio";

        return new SearchPoetHit
        {
            Id             = p.Id,
            Name           = p.Name,
            NameInBalochi  = p.NameInBalochi,
            Slug           = p.Slug,
            ProfilePicture = p.ProfilePicture,
            Era            = p.Era,
            IsVerified     = p.IsVerified,
            ContentCount   = p.ContentCount,
            FollowerCount  = p.FollowerCount,
            MatchedField   = matchedField,
        };
    }

    private static SearchBookHit ToBookHit(Book b) => new()
    {
        Id             = b.Id,
        Title          = b.Title,
        TitleInBalochi = b.TitleInBalochi,
        Slug           = b.Slug,
        CoverImage     = b.CoverImage,
        PublishedYear  = b.PublishedYear,
        Publisher      = b.Publisher,
        PoetName       = b.Poet.Name,
        PoetSlug       = b.Poet.Slug,
    };

    // ── Text utilities ────────────────────────────────────────────────────────

    private static string[] Tokenise(string query) =>
        query.ToLower().Trim()
             .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .Where(t => t.Length >= 2)
             .Distinct()
             .Take(6)
             .ToArray();

    /// <summary>
    /// Returns true if <paramref name="text"/> contains <paramref name="token"/>
    /// as a complete word (bounded by non-alphanumeric characters).
    /// </summary>
    private static bool ContainsWholeWord(string text, string token)
    {
        int idx = text.IndexOf(token, StringComparison.Ordinal);
        while (idx >= 0)
        {
            bool leftBound  = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
            bool rightBound = idx + token.Length >= text.Length
                              || !char.IsLetterOrDigit(text[idx + token.Length]);
            if (leftBound && rightBound) return true;
            idx = text.IndexOf(token, idx + 1, StringComparison.Ordinal);
        }
        return false;
    }

    /// <summary>
    /// Returns true if any word in <paramref name="text"/> is within
    /// <paramref name="maxDistance"/> Levenshtein edits of <paramref name="token"/>.
    /// Scans at most <paramref name="maxWords"/> words for performance.
    /// </summary>
    private static bool FuzzyWordMatch(string text, string token, int maxDistance, int maxWords = 80)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(token)) return false;

        int wordCount = 0;
        foreach (var word in SplitWords(text))
        {
            if (++wordCount > maxWords) break;
            // Quick length-based pre-filter
            if (Math.Abs(word.Length - token.Length) > maxDistance + 1) continue;
            if (Levenshtein(word.AsSpan(), token.AsSpan()) <= maxDistance)
                return true;
        }
        return false;
    }

    /// <summary>Yields all alphanumeric runs from <paramref name="text"/> as lowercase words.</summary>
    private static IEnumerable<string> SplitWords(string text)
    {
        int start = -1;
        for (int i = 0; i <= text.Length; i++)
        {
            bool isWordChar = i < text.Length && char.IsLetterOrDigit(text[i]);
            if (isWordChar  && start < 0) start = i;
            else if (!isWordChar && start >= 0) { yield return text[start..i].ToLower(); start = -1; }
        }
    }

    /// <summary>
    /// Compute Levenshtein edit distance using an O(min(|s|,|t|)) space algorithm.
    /// </summary>
    private static int Levenshtein(ReadOnlySpan<char> s, ReadOnlySpan<char> t)
    {
        if (s.Length == 0) return t.Length;
        if (t.Length == 0) return s.Length;

        // Always iterate over the longer string and keep the shorter as columns
        if (s.Length > t.Length) { var tmp = s; s = t; t = tmp; }

        var row = new int[s.Length + 1];
        for (int j = 0; j <= s.Length; j++) row[j] = j;

        for (int i = 1; i <= t.Length; i++)
        {
            int prev = row[0];
            row[0] = i;
            for (int j = 1; j <= s.Length; j++)
            {
                int cost = t[i - 1] == s[j - 1] ? 0 : 1;
                int curr = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), prev + cost);
                prev    = row[j];
                row[j]  = curr;
            }
        }
        return row[s.Length];
    }

    /// <summary>
    /// Extract a short snippet from <paramref name="text"/> centred around the
    /// first token match. Aligns to line boundaries when close.
    /// </summary>
    private static string? ExtractExcerpt(string text, string[] tokens, int maxLength = 160)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var lo = text.ToLower();

        int pos = -1;
        foreach (var token in tokens)
        {
            int idx = lo.IndexOf(token, StringComparison.Ordinal);
            if (idx >= 0 && (pos < 0 || idx < pos)) pos = idx;
        }
        if (pos < 0) pos = 0;

        // Align start to the nearest line break if one is within 60 chars
        int lineStart = text.LastIndexOf('\n', Math.Max(0, pos));
        int start = (lineStart >= 0 && pos - lineStart <= 60) ? lineStart + 1 : Math.Max(0, pos - 40);
        int end   = Math.Min(text.Length, start + maxLength);

        return (start > 0 ? "…" : "") + text[start..end].Trim() + (end < text.Length ? "…" : "");
    }
}
