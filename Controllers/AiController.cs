using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RekhtaBalochi.Controllers;

/// <summary>
/// Server-side proxy for the Balochi AI API.
/// Keeps the API key on the backend, reads the full SSE stream, then returns
/// the assembled translation as plain JSON — simple and CORS-safe.
/// </summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/ai")]
public class AiController : BaseApiController
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _apiKey;
    private readonly string _chatUrl;
    private readonly string _defaultModel;

    public AiController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _apiKey       = configuration["BalochiAI:ApiKey"]  ?? "";
        _chatUrl      = configuration["BalochiAI:BaseUrl"]  ?? "https://balochiai.com/api/chat";
        _defaultModel = configuration["BalochiAI:Model"]   ?? "zantkar";
    }

    // ── POST /api/ai/translate ────────────────────────────────────────────────
    // Body:     { "body": "<Balochi poem text>" }
    // Response: { "success": true, "data": { "translation": "..." } }
    [HttpPost("translate")]
    public async Task<IActionResult> TranslateToEnglish(
        [FromBody] TranslateRequestDto dto,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Body))
            return BadRequest(new { message = "body is required" });

        if (string.IsNullOrWhiteSpace(_apiKey))
            return StatusCode(503, new { message = "BalochiAI:ApiKey is not configured on the server" });

        var prompt = string.Join("\n",
            "You are a Balochi poetry translator.",
            "Translate the following Balochi poem into English.",
            "Preserve the poetic tone, rhythm, and emotional depth.",
            "Output ONLY the English translation — no notes, no explanation, no preamble.\n",
            dto.Body.Trim());

        var requestBody = JsonSerializer.Serialize(new
        {
            message = prompt,
            model   = _defaultModel,
        });

        try
        {
            var client  = _httpClientFactory.CreateClient("BalochiAI");
            var request = new HttpRequestMessage(HttpMethod.Post, _chatUrl)
            {
                Content = new StringContent(requestBody, Encoding.UTF8, "application/json"),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            using var upstreamResponse = await client.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, ct);

            var rawBody = await upstreamResponse.Content.ReadAsStringAsync(ct);

            if (!upstreamResponse.IsSuccessStatusCode)
                return StatusCode((int)upstreamResponse.StatusCode,
                    new { message = $"Balochi AI error: {rawBody}" });

            // The upstream sends SSE: each line looks like  data: {"text":"…"}
            // Collect all text chunks and assemble the full translation.
            var sb = new StringBuilder();
            foreach (var line in rawBody.Split('\n'))
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith("data:")) continue;

                var payload = trimmed[5..].Trim();
                if (payload == "[DONE]") break;
                if (payload.Contains("---FOLLOWUP---")) break;

                try
                {
                    using var doc = JsonDocument.Parse(payload);
                    if (doc.RootElement.TryGetProperty("text", out var textEl))
                        sb.Append(textEl.GetString());
                }
                catch
                {
                    // malformed chunk — skip
                }
            }

            var translation = sb.ToString().Trim();

            // If SSE parsing yielded nothing, treat the whole body as plain text
            if (string.IsNullOrWhiteSpace(translation))
                translation = rawBody.Trim();

            // Strip Balochi AI's preamble lines (e.g. "Balochi AI is analyzing your request...")
            // The actual poem translation starts after any such intro sentence(s).
            translation = StripPreamble(translation);

            return OkResponse(new { translation });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
        catch (Exception ex)
        {
            return StatusCode(502, new { message = $"Proxy error: {ex.Message}" });
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Removes preamble/thinking lines that Balochi AI prepends before the
    /// actual translation (e.g. "Balochi AI is analyzing your request...").
    /// Strategy: if the text contains a blank line, everything before the
    /// first blank line is treated as preamble and discarded — the poem
    /// translation always starts after it.  If there is no blank line but
    /// the first line looks like a meta-sentence (ends with "..." or matches
    /// a known prefix), that line alone is stripped.
    /// </summary>
    private static string StripPreamble(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;

        // Split into paragraphs separated by one or more blank lines
        var paragraphs = Regex.Split(text.Trim(), @"\r?\n(\s*\r?\n)+");

        if (paragraphs.Length > 1)
        {
            // If the first paragraph looks like a preamble (short, ends with
            // "..." or contains known trigger words), skip it.
            var first = paragraphs[0].Trim();
            bool looksLikePreamble =
                first.EndsWith("...") ||
                Regex.IsMatch(first, @"\b(analyz|translat|processing|moment|request)\b",
                    RegexOptions.IgnoreCase);

            if (looksLikePreamble)
                return string.Join("\n\n", paragraphs[1..]).Trim();
        }

        // No blank-line separator — strip a single leading preamble line
        var lines = text.Split('\n');
        if (lines.Length > 1)
        {
            var firstLine = lines[0].Trim();
            bool looksLikePreamble =
                firstLine.EndsWith("...") ||
                Regex.IsMatch(firstLine, @"\b(analyz|translat|processing|moment|request)\b",
                    RegexOptions.IgnoreCase);

            if (looksLikePreamble)
                return string.Join("\n", lines[1..]).Trim();
        }

        return text;
    }
}

// ── DTO ───────────────────────────────────────────────────────────────────────

public class TranslateRequestDto
{
    public string Body { get; set; } = string.Empty;
}
