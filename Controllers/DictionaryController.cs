using System.Data;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace RekhtaBalochi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DictionaryController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<DictionaryController> _logger;
    private readonly string? _csBalad;
    private readonly string? _csSyadGanj;

    public DictionaryController(
        IHttpClientFactory httpClientFactory,
        ILogger<DictionaryController> logger,
        IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _logger            = logger;
        // Note: the DB named "BalochiDictionaryBalad" holds the Words table (Balochi↔English↔Urdu)
        // and the DB named "SyadGanj" holds the wordbook table (langFullWord / entry)
        _csSyadGanj        = config.GetConnectionString("BalochiDictionaryBalad");
        _csBalad           = config.GetConnectionString("SyadGanj");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/Dictionary/test   — diagnostics: checks both DB connections
    //                              and lists all tables found in each DB
    // ─────────────────────────────────────────────────────────────────────────
    [HttpGet("test")]
    public async Task<IActionResult> Test()
    {
        var results = new Dictionary<string, object>();

        // ── SyadGanj ──────────────────────────────────────────────────────────
        results["syadGanj_connString"] = string.IsNullOrEmpty(_csSyadGanj) ? "MISSING in appsettings" : _csSyadGanj;
        try
        {
            await using var conn = new SqlConnection(_csSyadGanj);
            await conn.OpenAsync();
            results["syadGanj_database"] = conn.Database;

            // List all user tables so we can see exactly what's there
            var tables = new List<string>();
            await using (var cmd = new SqlCommand(
                "SELECT TABLE_SCHEMA + '.' + TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME", conn))
            await using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync()) tables.Add(r.GetString(0));

            results["syadGanj_tables"] = tables;

            // Try to read from Words if it exists
            if (tables.Any(t => t.EndsWith(".Words", StringComparison.OrdinalIgnoreCase)))
            {
                await using var cmd2 = new SqlCommand("SELECT TOP 1 _id, Balochi, English, Urdu FROM Words", conn);
                await using var r2 = await cmd2.ExecuteReaderAsync();
                results["syadGanj_sample"] = await r2.ReadAsync()
                    ? new { status = "OK", balochi = r2["Balochi"]?.ToString(), english = r2["English"]?.ToString() }
                    : (object)new { status = "Table exists but is empty" };
            }
            else
            {
                results["syadGanj_sample"] = new { status = "Table 'Words' NOT FOUND — see syadGanj_tables for actual table names" };
            }
        }
        catch (Exception ex) { results["syadGanj_error"] = ex.Message; }

        // ── Balad ─────────────────────────────────────────────────────────────
        results["balad_connString"] = string.IsNullOrEmpty(_csBalad) ? "MISSING in appsettings" : _csBalad;
        try
        {
            await using var conn = new SqlConnection(_csBalad);
            await conn.OpenAsync();
            results["balad_database"] = conn.Database;

            var tables = new List<string>();
            await using (var cmd = new SqlCommand(
                "SELECT TABLE_SCHEMA + '.' + TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME", conn))
            await using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync()) tables.Add(r.GetString(0));

            results["balad_tables"] = tables;

            if (tables.Any(t => t.EndsWith(".wordbook", StringComparison.OrdinalIgnoreCase)))
            {
                await using var cmd2 = new SqlCommand("SELECT TOP 1 id, langFullWord, entry FROM wordbook", conn);
                await using var r2 = await cmd2.ExecuteReaderAsync();
                results["balad_sample"] = await r2.ReadAsync()
                    ? new { status = "OK", word = r2["langFullWord"]?.ToString() }
                    : (object)new { status = "Table exists but is empty" };
            }
            else
            {
                results["balad_sample"] = new { status = "Table 'wordbook' NOT FOUND — see balad_tables for actual table names" };
            }
        }
        catch (Exception ex) { results["balad_error"] = ex.Message; }

        return Ok(results);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/Dictionary/search?q=hello&lang=auto
    //
    // lang values: auto (default) | english | urdu | balochi
    //
    // Returns results from both dictionary databases combined.
    // ─────────────────────────────────────────────────────────────────────────
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] string lang = "auto",
        [FromQuery] int pageSize = 20)
    {
        q = q?.Trim() ?? string.Empty;
        if (q.Length < 1)
            return BadRequest(new { error = "Query is required." });

        pageSize = Math.Clamp(pageSize, 1, 50);

        // ── Detect language ─────────────────────────────────────────────────
        var detectedLang = lang.ToLower() == "auto" ? DetectLanguage(q) : lang.ToLower();

        // ── Search Labz Balad (BalochiDictionaryBalad → Words table) ─────────
        var (syadResults, syadError) = await SearchSyadGanj(q, detectedLang, pageSize);

        // ── Search SyadGanj wordbook ─────────────────────────────────────────
        // • Balochi input  → search wordbook directly with the user's query
        // • English / Urdu → extract Balochi meanings from Labz Balad results
        //                    and search those in the wordbook automatically
        List<BaladResult> baladResults;
        string? baladError;

        if (detectedLang is "english" or "urdu")
        {
            // Collect distinct Balochi words returned by Labz Balad
            var balochiTerms = syadResults
                .Where(r => !string.IsNullOrWhiteSpace(r.Balochi))
                .Select(r => r.Balochi!)
                .Distinct()
                .Take(5)           // cap to avoid too many DB round-trips
                .ToList();

            if (balochiTerms.Count > 0)
            {
                var allBalad   = new List<BaladResult>();
                string? firstErr = null;

                foreach (var bWord in balochiTerms)
                {
                    // Balochi script → search Balochi column in wordbook
                    var (extras, err) = await SearchBalad(bWord, "balochi", pageSize);
                    allBalad.AddRange(extras);
                    firstErr ??= err;
                }

                baladError = firstErr;
                // Deduplicate by word text
                baladResults = allBalad
                    .GroupBy(r => (r.FullWordWithSymbol ?? r.LangFullWord ?? "").Trim())
                    .Select(g => g.First())
                    .ToList();
            }
            else
            {
                baladResults = new List<BaladResult>();
                baladError   = null;
            }
        }
        else
        {
            // Balochi or auto-detected non-English: search wordbook directly
            (baladResults, baladError) = await SearchBalad(q, detectedLang, pageSize);
        }

        return Ok(new
        {
            query        = q,
            lang         = detectedLang,
            totalResults = syadResults.Count + baladResults.Count,
            syadGanj     = syadResults,
            balad        = baladResults,
            errors = new { syadGanj = syadError, balad = baladError }
        });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/Dictionary/lookup?word=یات
    //
    // Used by the poem word-click popup.
    // Always treats the input as Balochi (script or roman) so that:
    //   • Arabic-script words → search Balochi column in Words + langFullWord in wordbook
    //   • Latin/roman words   → search BalochiRoman column in Words + langFullWord in wordbook
    // Searches BOTH local databases in parallel, then falls back to thebalochi.com
    // if nothing is found locally.
    // ─────────────────────────────────────────────────────────────────────────
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return BadRequest(new { error = "Word is required." });

        var trimmed = word.Trim();

        // Run both local DB searches in parallel, always in "balochi" mode + exact match
        // (Arabic script → Balochi col, Latin → BalochiRoman col; = not LIKE)
        var wordsTask    = SearchSyadGanj(trimmed, "balochi", 5, exactMatch: true);
        var wordbookTask = SearchBalad(trimmed,    "balochi", 5, exactMatch: true);
        await Task.WhenAll(wordsTask, wordbookTask);

        var (wordsResults,    _) = wordsTask.Result;
        var (wordbookResults, _) = wordbookTask.Result;

        bool hasLocal = wordsResults.Count > 0 || wordbookResults.Count > 0;

        if (hasLocal)
        {
            return Ok(new
            {
                word      = trimmed,
                found     = true,
                source    = "local",
                // Labz Balad (BalochiDictionaryBalad → Words)
                labzBalad = wordsResults.Select(r => new
                {
                    balochi      = r.Balochi,
                    balochiRoman = r.BalochiRoman,
                    english      = r.English,
                    urdu         = r.Urdu,
                }),
                // SyadGanj (SyadGanj DB → wordbook)
                syadGanj = wordbookResults.Select(r => new
                {
                    word  = r.FullWordWithSymbol ?? r.LangFullWord,
                    entry = r.Entry,
                }),
                sourceUrl = (string?)null,
            });
        }

        // Nothing found locally — fall back to thebalochi.com scraper
        return await LookupOnline(trimmed);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  BalochiDictionaryBalad  (Words table)
    //  Columns: _id, entry, Balochi, BalochiRoman, English, Urdu
    //  • English  → search English column only
    //  • Urdu     → search Urdu column only
    //  • Balochi  → Arabic-script query  → search Balochi
    //              Latin-script query    → search BalochiRoman
    // ═════════════════════════════════════════════════════════════════════════
    private async Task<(List<SyadGanjResult> Results, string? Error)> SearchSyadGanj(
        string q, string lang, int top, bool exactMatch = false)
    {
        var results = new List<SyadGanjResult>();
        if (string.IsNullOrEmpty(_csSyadGanj))
            return (results, "BalochiDictionaryBalad connection string missing in appsettings.json");

        try
        {
            await using var conn = new SqlConnection(_csSyadGanj);
            await conn.OpenAsync();

            // For "balochi" mode decide column by script: Arabic chars → Balochi, Latin → BalochiRoman
            bool isArabicScript = q.Any(c => c >= 0x0600 && c <= 0x06FF);

            // ── Build SQL ────────────────────────────────────────────────────────
            string sql;
            if (exactMatch)
            {
                // Poetry word-click — search Balochi AND BalochiRoman simultaneously:
                //   • NormCol strips diacritics from the DB column value
                //   • @q is already stripped (StripArabicDiacritics) on the C# side
                //   • LOWER() on both sides for case-insensitive Roman comparison
                //   • Arabic-script words match Balochi col; Latin words match BalochiRoman col
                sql = lang switch
                {
                    "urdu" =>
                        $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu " +
                        $"FROM Words WHERE {NormCol("Urdu")} = @q " +
                        $"ORDER BY LEN(ISNULL(Urdu,''))",

                    _ =>  // "balochi" or auto-detected
                        // Balochi-script words: exact match with diacritic normalisation (@scriptQ)
                        // Roman/Latin words:    LIKE %…% fuzzy match                   (@romanQ)
                        // Both params bound below; SQL uses named params @scriptQ / @romanQ
                        $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu " +
                        $"FROM Words " +
                        $"WHERE {NormCol("Balochi")} = @scriptQ " +
                        $"   OR BalochiRoman LIKE @romanQ " +
                        $"ORDER BY LEN(ISNULL(Balochi,''))",
                };
            }
            else
            {
                // Dictionary browse — fuzzy LIKE search per selected language
                sql = lang switch
                {
                    "urdu"    => $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu FROM Words WHERE Urdu LIKE @q ORDER BY LEN(ISNULL(Urdu,''))",
                    "balochi" => isArabicScript
                                 ? $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu FROM Words WHERE Balochi LIKE @q ORDER BY LEN(ISNULL(Balochi,''))"
                                 : $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu FROM Words WHERE BalochiRoman LIKE @q ORDER BY LEN(ISNULL(BalochiRoman,''))",
                    _         => $"SELECT TOP ({top}) _id, entry, Balochi, BalochiRoman, English, Urdu FROM Words WHERE English LIKE @q ORDER BY LEN(ISNULL(English,''))",
                };
            }

            await using var cmd = new SqlCommand(sql, conn);

            if (exactMatch && lang != "urdu")
            {
                // Two separate params: script exact-match and roman fuzzy
                cmd.Parameters.Add("@scriptQ", SqlDbType.NVarChar, 200).Value = StripArabicDiacritics(q);
                cmd.Parameters.Add("@romanQ",  SqlDbType.NVarChar, 200).Value = $"%{q}%";
            }
            else
            {
                var paramVal = exactMatch ? StripArabicDiacritics(q) : $"%{q}%";
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value = paramVal;
            }

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new SyadGanjResult
                {
                    Id           = reader["_id"]          is int i ? i : 0,
                    Entry        = reader["entry"]         as string,
                    Balochi      = reader["Balochi"]       as string,
                    BalochiRoman = reader["BalochiRoman"]  as string,
                    English      = reader["English"]       as string,
                    Urdu         = reader["Urdu"]          as string,
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("SyadGanj lookup failed for '{Q}': {Msg}", q, ex.Message);
            return (results, ex.Message);
        }

        return (results, null);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  SyadGanj database  (wordbook table)
    //  Columns: id, langFullWord, entry, FullWordwithSymbol
    //  • Search in langFullWord and FullWordwithSymbol only (NOT entry)
    //  • Display:  FullWordwithSymbol (heading) + entry (body)
    // ═════════════════════════════════════════════════════════════════════════
    private async Task<(List<BaladResult> Results, string? Error)> SearchBalad(
        string q, string lang, int top, bool exactMatch = false)
    {
        var results = new List<BaladResult>();
        if (string.IsNullOrEmpty(_csBalad))
            return (results, "SyadGanj connection string missing in appsettings.json");

        try
        {
            await using var conn = new SqlConnection(_csBalad);
            await conn.OpenAsync();

            string sql = exactMatch
                ? $"SELECT TOP ({top}) id, langFullWord, entry, FullWordwithSymbol FROM wordbook WHERE {NormCol("langFullWord")} = @q OR {NormCol("FullWordwithSymbol")} = @q ORDER BY LEN(ISNULL(langFullWord,''))"
                : $"SELECT TOP ({top}) id, langFullWord, entry, FullWordwithSymbol FROM wordbook WHERE langFullWord LIKE @q OR FullWordwithSymbol LIKE @q ORDER BY LEN(ISNULL(langFullWord,''))";

            await using var cmd = new SqlCommand(sql, conn);
            var paramVal = exactMatch ? StripArabicDiacritics(q) : $"%{q}%";
            cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value = paramVal;

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new BaladResult
                {
                    Id                = reader["id"]                 is int i ? i : 0,
                    LangFullWord      = reader["langFullWord"]       as string,
                    Entry             = reader["entry"]              as string,
                    FullWordWithSymbol = reader["FullWordwithSymbol"] as string,
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Balad lookup failed for '{Q}': {Msg}", q, ex.Message);
            return (results, ex.Message);
        }

        return (results, null);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Language detection
    // ═════════════════════════════════════════════════════════════════════════
    private static string DetectLanguage(string q)
    {
        // Arabic/Urdu/Balochi Perso-Arabic script: Unicode block U+0600–U+06FF
        var arabicCount  = q.Count(c => c >= 0x0600 && c <= 0x06FF);
        var latinCount   = q.Count(char.IsLetter) - arabicCount;

        if (arabicCount > latinCount) return "urdu";   // treat as Urdu/Balochi script
        return "english";
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Diacritic handling — C# side (strips harakat from the query)
    //
    //  Chars removed:
    //    U+064B ً  fathatan      U+064C ٌ  dammatan      U+064D ٍ  kasratan
    //    U+064E َ  fathah        U+064F ُ  dammah        U+0650 ِ  kasrah
    //    U+0651 ّ  shadda        U+0652 ْ  sukun         U+0640 ـ  tatweel
    //    U+0670 ٰ  superscript-alef
    // ═════════════════════════════════════════════════════════════════════════
    private static readonly char[] DiacriticChars =
    [
        'ً', 'ٌ', 'ٍ', 'َ', 'ُ',
        'ِ', 'ّ', 'ْ', 'ٰ', 'ـ',
    ];

    private static string StripArabicDiacritics(string s) =>
        new string(s.Where(c => !DiacriticChars.Contains(c)).ToArray());

    // ─────────────────────────────────────────────────────────────────────────
    //  Diacritic handling — SQL side
    //
    //  Wraps a column name in nested REPLACE() calls that remove the same
    //  diacritic chars. This normalises whatever is stored in the DB so that
    //  آھِرَت (with diacritics) and آھرت (without) compare as equal.
    //
    //  Does NOT rely on COLLATE Arabic_CI_AI, which isn't guaranteed on LocalDB.
    // ─────────────────────────────────────────────────────────────────────────
    private static string NormCol(string col)
    {
        // Build: REPLACE(REPLACE(…REPLACE(col, N'x', N'')…), N'y', N'')
        var expr = col;
        foreach (var c in DiacriticChars)
            expr = $"REPLACE({expr},N'{c}',N'')";
        return expr;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Online scraper fallback (original thebalochi.com logic)
    // ═════════════════════════════════════════════════════════════════════════
    private async Task<IActionResult> LookupOnline(string word)
    {
        var encodedWord = Uri.EscapeDataString(word);
        var url         = $"https://thebalochi.com/balochidictionary/bal/{encodedWord}";

        try
        {
            var client = _httpClientFactory.CreateClient("DictionaryClient");
            var html   = await client.GetStringAsync(url);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            foreach (var n in doc.DocumentNode
                .SelectNodes("//script | //style | //noscript")?.ToList()
                ?? new List<HtmlNode>())
                n.Remove();

            var pageText = Regex.Replace(
                HtmlEntity.DeEntitize(
                    (doc.DocumentNode.SelectSingleNode("//body") ?? doc.DocumentNode).InnerText),
                @"\s+", " ").Trim();

            var records = TryParseTableStrategy(doc);
            if (records.Count == 0) records = TryParseRecordIdStrategy(pageText);
            if (records.Count == 0) records = TryParseMarkerFallback(pageText);

            if (records.Count == 0)
                return Ok(new { word, found = false, records = Array.Empty<object>(), sourceUrl = url });

            return Ok(new
            {
                word,
                found       = true,
                source      = "online",
                recordCount = records.Count,
                records     = records.Select((r, i) => new
                {
                    index        = i + 1,
                    english      = r.English,
                    roman        = r.Roman,
                    urdu         = (string?)null,
                    balochi      = (string?)null,
                    partOfSpeech = r.PartOfSpeech,
                }),
                sourceUrl = url,
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("Dictionary fetch failed for '{Word}': {Message}", word, ex.Message);
            return Ok(new { word, found = false, records = Array.Empty<object>(), sourceUrl = url, error = "Could not reach dictionary." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error looking up '{Word}'", word);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Result record types
    // ─────────────────────────────────────────────────────────────────────────
    private class SyadGanjResult
    {
        public int     Id           { get; set; }
        public string? Entry        { get; set; }
        public string? Balochi      { get; set; }
        public string? BalochiRoman { get; set; }
        public string? English      { get; set; }
        public string? Urdu         { get; set; }
    }

    private class BaladResult
    {
        public int     Id                 { get; set; }
        public string? LangFullWord       { get; set; }
        public string? Entry              { get; set; }
        public string? FullWordWithSymbol { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Scraper helpers (unchanged from original)
    // ─────────────────────────────────────────────────────────────────────────
    private record DictRecord(string? English, string? Roman, string? PartOfSpeech);

    private static List<DictRecord> TryParseTableStrategy(HtmlDocument doc)
    {
        var records = new List<DictRecord>();
        var englishLabels = doc.DocumentNode.SelectNodes(
            "//td[normalize-space(text())='English'] | //th[normalize-space(text())='English']");
        if (englishLabels == null) return records;
        foreach (var engLabel in englishLabels)
        {
            var engValue = engLabel.SelectSingleNode("following-sibling::td[1] | following-sibling::th[1]");
            var english  = Clean(engValue?.InnerText);
            if (string.IsNullOrEmpty(english)) continue;
            string? roman = null, pos = null;
            var ancestor = FindRecordAncestor(engLabel);
            if (ancestor != null)
            {
                var romanLabel = ancestor.SelectSingleNode(".//td[normalize-space(text())='Roman'] | .//th[normalize-space(text())='Roman']");
                roman = Clean(romanLabel?.SelectSingleNode("following-sibling::td[1] | following-sibling::th[1]")?.InnerText);
                var posLabel = ancestor.SelectSingleNode(".//td[contains(text(),'Part of Speech')] | .//th[contains(text(),'Part of Speech')]");
                pos = ExtractEnglishPos(Clean(posLabel?.SelectSingleNode("following-sibling::td[1] | following-sibling::th[1]")?.InnerText));
            }
            records.Add(new DictRecord(english, roman, pos));
        }
        return records;
    }

    private static List<DictRecord> TryParseRecordIdStrategy(string pageText)
    {
        var records = new List<DictRecord>();
        var recordIdRx   = new Regex(@"Record\s*ID\s*\d+", RegexOptions.IgnoreCase);
        var recordIdHits = recordIdRx.Matches(pageText);
        if (recordIdHits.Count == 0) return records;
        for (int i = 0; i < recordIdHits.Count; i++)
        {
            var hit       = recordIdHits[i];
            var prevEnd   = i > 0 ? recordIdHits[i - 1].Index + recordIdHits[i - 1].Length : 0;
            var before    = pageText[prevEnd..hit.Index].Trim();
            var afterStart = hit.Index + hit.Length;
            var afterEnd  = i + 1 < recordIdHits.Count ? recordIdHits[i + 1].Index : pageText.Length;
            var after     = pageText[afterStart..afterEnd].Trim();
            var engRx     = new Regex(@"(?:^|.*\s)English\s+(.+?)$", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            var engMatch  = engRx.Match(before);
            var english   = engMatch.Success ? Clean(engMatch.Groups[1].Value) : null;
            if (string.IsNullOrEmpty(english))
            {
                var simple = Regex.Match(before, @"English\s+(.+)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (simple.Success) english = Clean(simple.Groups[1].Value);
            }
            if (string.IsNullOrEmpty(english) || !Regex.IsMatch(english, @"[a-zA-Z]")) continue;
            var romanMatch = Regex.Match(after, @"Roman\s*(?<roman>[^\s]+(?:\s+[^\s]+){0,3}?)\s+(?:Balochi|Part\s+of\s+Speech|star_outline|share|$)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            var roman = romanMatch.Success ? Clean(romanMatch.Groups["roman"].Value) : null;
            if (!string.IsNullOrEmpty(roman) && roman.Split(' ').Length > 4) roman = roman.Split(' ')[0];
            var posMatch = Regex.Match(after, @"Part\s+of\s+Speech\s+(.+?)(?:\s+star_outline|\s+share|\s+English\s|\s*$)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            var pos = posMatch.Success ? ExtractEnglishPos(Clean(posMatch.Groups[1].Value)) : null;
            records.Add(new DictRecord(english, roman, pos));
        }
        return records;
    }

    private static List<DictRecord> TryParseMarkerFallback(string pageText)
    {
        var records     = new List<DictRecord>();
        var markerMatch = Regex.Match(pageText, @"\d+\s*رکارڈ\s*دست\s*کپتگ\.?\s*", RegexOptions.Singleline);
        var section     = markerMatch.Success ? pageText[(markerMatch.Index + markerMatch.Length)..].Trim() : pageText;
        var rx          = new Regex(@"English\s+(?<english>.+?)\s+Roman\s*(?<roman>\S+)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        foreach (Match m in rx.Matches(section))
        {
            var english = Regex.Replace(Clean(m.Groups["english"].Value), @"\s+Record\s*ID.*$", "", RegexOptions.IgnoreCase).Trim();
            var roman   = Clean(m.Groups["roman"].Value);
            if (!string.IsNullOrEmpty(english) && Regex.IsMatch(english, @"[a-zA-Z]"))
                records.Add(new DictRecord(english, roman, null));
        }
        return records;
    }

    private static HtmlNode? FindRecordAncestor(HtmlNode node)
    {
        var cur = node.ParentNode;
        while (cur != null)
        {
            var tag = cur.Name.ToLowerInvariant();
            var cls = cur.GetAttributeValue("class", "").ToLowerInvariant();
            if (tag is "table" or "tbody") return cur;
            if (tag is "div" or "li" or "article" or "section")
                if (cls.Contains("record") || cls.Contains("entry") || cls.Contains("card") || cls.Contains("result") || cls.Contains("item"))
                    return cur;
            cur = cur.ParentNode;
        }
        return null;
    }

    private static string? ExtractEnglishPos(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = Regex.Match(raw, @"[-–]\s*([A-Za-z][A-Za-z\s]*)");
        if (m.Success) return m.Groups[1].Value.Trim();
        var eng = Regex.Match(raw, @"[A-Za-z][A-Za-z\s]*");
        return eng.Success ? eng.Value.Trim() : null;
    }

    private static string Clean(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        return Regex.Replace(HtmlEntity.DeEntitize(s).Trim(), @"\s+", " ");
    }
}
