using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EventPlatform.Services.Helpers;

public static class SlugHelper
{
    public const int MaxLength = 80;

    private static readonly Regex ValidSlugRegex = new("^[a-z0-9]+(?:-[a-z0-9]+)*$");

    public static string Generate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "event";

        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        var lastWasDash = false;

        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(c);
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length > MaxLength)
            slug = slug[..MaxLength].Trim('-');

        return slug.Length == 0 ? "event" : slug;
    }

    public static bool IsValid(string? slug) =>
        !string.IsNullOrEmpty(slug) && slug.Length <= MaxLength && ValidSlugRegex.IsMatch(slug);
}
