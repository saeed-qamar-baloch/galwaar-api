using System.Text.RegularExpressions;

namespace RekhtaBalochi.Helpers;

public static class SlugHelper
{
    public static string GenerateSlug(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        // Lowercase
        string slug = text.ToLowerInvariant();

        // Replace spaces and special characters with hyphens
        slug = Regex.Replace(slug, @"[^a-z0-9\s\-]", "");
        slug = Regex.Replace(slug, @"[\s\-]+", "-");
        slug = slug.Trim('-');

        return slug;
    }

    public static string GenerateUniqueSlug(string text, IEnumerable<string> existingSlugs)
    {
        string baseSlug = GenerateSlug(text);
        string slug = baseSlug;
        int counter = 1;

        while (existingSlugs.Contains(slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }
}
