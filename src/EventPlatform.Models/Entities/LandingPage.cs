using System.Text.Json;
using System.Text.Json.Serialization;

namespace EventPlatform.Models.Entities;

public class LandingPage
{
    public int EventId { get; set; }
    public string TemplateKey { get; set; } = "classic";
    public string? HeroHeading { get; set; }
    public string? HeroSubheading { get; set; }
    public string? BannerUrl { get; set; }
    public List<string> Highlights { get; set; } = new();
    public string PrimaryColor { get; set; } = "#4f46e5";
    public string BackgroundColor { get; set; } = "#ffffff";
    public string TextColor { get; set; } = "#1f2937";
    public string FontFamily { get; set; } = "Inter";
    public List<LandingSection> Sections { get; set; } = new();

    [JsonIgnore]
    public string? HighlightsJson
    {
        get => JsonSerializer.Serialize(Highlights);
        set => Highlights = string.IsNullOrWhiteSpace(value)
            ? new List<string>()
            : JsonSerializer.Deserialize<List<string>>(value) ?? new List<string>();
    }
}

public class LandingSection
{
    public int SectionId { get; set; }
    public string SectionType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }

    public JsonElement? Content { get; set; }

    [JsonIgnore]
    public string? ContentJson
    {
        get => Content?.GetRawText();
        set => Content = string.IsNullOrWhiteSpace(value)
            ? null
            : JsonDocument.Parse(value).RootElement.Clone();
    }
}
