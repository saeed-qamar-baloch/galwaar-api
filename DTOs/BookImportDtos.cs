namespace RekhtaBalochi.DTOs;

/// <summary>Represents a single poem extracted from a PDF during the parse step.</summary>
public class ExtractedPoem
{
    /// <summary>Temporary client-side ID so the frontend can track edits/deletions.</summary>
    public string TempId { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>Detected title (English / transliterated). May be empty if none detected.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Detected Balochi-script title, if the first line looks like Balochi.</summary>
    public string TitleInBalochi { get; set; } = string.Empty;

    /// <summary>Poem body text.</summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>PDF page where this poem starts.</summary>
    public int PageNumber { get; set; }
}

/// <summary>Response returned by the parse endpoint.</summary>
public class ParsePdfResponse
{
    public List<ExtractedPoem> Poems { get; set; } = new();
    public int TotalPages { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int TotalPoemsDetected { get; set; }
}

/// <summary>One poem item sent back by the frontend after the user has reviewed/edited.</summary>
public class ImportPoemItem
{
    public string Title { get; set; } = string.Empty;
    public string? TitleInBalochi { get; set; }
    public string Body { get; set; } = string.Empty;
    public int PoetId { get; set; }
    public bool Publish { get; set; } = false;
}

/// <summary>Payload for the bulk-save endpoint.</summary>
public class BulkImportRequest
{
    public List<ImportPoemItem> Poems { get; set; } = new();
}

/// <summary>Result returned after bulk save.</summary>
public class BulkImportResult
{
    public int Imported { get; set; }
    public int Published { get; set; }
    public List<string> Errors { get; set; } = new();
}
