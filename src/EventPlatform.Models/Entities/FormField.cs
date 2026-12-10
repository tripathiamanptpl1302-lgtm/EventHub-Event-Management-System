using System.Text.Json;
using System.Text.Json.Serialization;

namespace EventPlatform.Models.Entities;

public class FormField
{
    public int FormFieldId { get; set; }

    public string? SystemKey { get; set; }

    public string Label { get; set; } = string.Empty;
    public string FieldType { get; set; } = "ShortText";
    public bool IsRequired { get; set; }
    public string? Placeholder { get; set; }
    public List<string> Options { get; set; } = new();
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public int SortOrder { get; set; }

    [JsonIgnore]
    public string? OptionsJson
    {
        get => JsonSerializer.Serialize(Options);
        set => Options = string.IsNullOrWhiteSpace(value)
            ? new List<string>()
            : JsonSerializer.Deserialize<List<string>>(value) ?? new List<string>();
    }
}
