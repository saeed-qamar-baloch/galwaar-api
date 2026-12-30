namespace RekhtaBalochi.Models.Entities;

public class Language
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    public string Code { get; set; } = string.Empty; // e.g., "bal-makrani", "bal-sulemani", "ur", "fa"
    public string? Script { get; set; }               // e.g., "Arabic", "Latin", "Nastaliq"
    public bool IsRightToLeft { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    public virtual ICollection<Content> Contents { get; set; } = new List<Content>();
}
