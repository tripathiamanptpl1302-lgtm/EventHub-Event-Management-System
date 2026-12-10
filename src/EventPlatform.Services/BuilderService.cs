using System.Text.Json;
using System.Text.RegularExpressions;
using EventPlatform.Data.Repositories;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Entities;
using EventPlatform.Services.Helpers;

namespace EventPlatform.Services;

public interface IBuilderService
{
    Task<LandingPage> GetLandingAsync(int eventId, int organizationId);
    Task SaveLandingAsync(int eventId, int organizationId, LandingPage landing);
    Task<List<FormField>> GetFormFieldsAsync(int eventId, int organizationId);
    Task SaveFormFieldsAsync(int eventId, int organizationId, List<FormField> fields);
    Task<List<TicketCategory>> GetTicketCategoriesAsync(int eventId, int organizationId);
    Task SaveTicketCategoriesAsync(int eventId, int organizationId, List<TicketCategory> categories);
}

public class BuilderService : IBuilderService
{
    private const int MaxSections = 20;
    private const int MaxSectionJsonLength = 30_000;
    private const int MaxFields = 30;
    private const int MaxOptions = 50;
    private const int MaxTicketCategories = 20;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Regex HexColorRegex = new("^#[0-9a-fA-F]{6}$");

    private readonly IBuilderRepository _repository;

    public BuilderService(IBuilderRepository repository)
    {
        _repository = repository;
    }

    public Task<LandingPage> GetLandingAsync(int eventId, int organizationId) =>
        _repository.GetLandingAsync(eventId, organizationId);

    public Task SaveLandingAsync(int eventId, int organizationId, LandingPage landing)
    {
        ValidateLanding(landing);

        for (var i = 0; i < landing.Sections.Count; i++)
            landing.Sections[i].SortOrder = i + 1;

        var sectionsJson = JsonSerializer.Serialize(landing.Sections, JsonOptions);
        return _repository.SaveLandingAsync(eventId, organizationId, landing, sectionsJson);
    }

    private static void ValidateLanding(LandingPage landing)
    {
        if (!LandingTemplates.All.Contains(landing.TemplateKey))
            throw new BusinessException("Please choose a valid template.");

        if (!LandingFonts.All.Contains(landing.FontFamily))
            throw new BusinessException("Please choose a font from the list.");

        foreach (var color in new[] { landing.PrimaryColor, landing.BackgroundColor, landing.TextColor })
        {
            if (string.IsNullOrEmpty(color) || !HexColorRegex.IsMatch(color))
                throw new BusinessException("Colors must be hex values like #4f46e5.");
        }

        landing.HeroHeading = TrimTo(landing.HeroHeading, 200);
        landing.HeroSubheading = TrimTo(landing.HeroSubheading, 400);

        if (!UrlValidator.IsSafe(landing.BannerUrl))
            throw new BusinessException("Invalid banner image link.");

        landing.Highlights = landing.Highlights
            .Where(h => !string.IsNullOrWhiteSpace(h))
            .Select(h => h.Trim())
            .ToList();

        if (landing.Highlights.Count > 10 || landing.Highlights.Any(h => h.Length > 150))
            throw new BusinessException("You can add up to 10 highlights of max 150 characters each.");

        if (landing.Sections.Count > MaxSections)
            throw new BusinessException($"A page can have at most {MaxSections} sections.");

        foreach (var section in landing.Sections)
        {
            if (!SectionTypes.All.Contains(section.SectionType))
                throw new BusinessException($"Unknown section type '{section.SectionType}'.");

            section.Title = section.Title?.Trim() ?? string.Empty;
            if (section.Title.Length is 0 or > 150)
                throw new BusinessException("Every section needs a title (max 150 characters).");

            if (section.Content is { } content)
            {
                if (content.ValueKind != JsonValueKind.Object)
                    throw new BusinessException($"Section '{section.Title}' has invalid content.");

                if (content.GetRawText().Length > MaxSectionJsonLength)
                    throw new BusinessException($"Section '{section.Title}' is too long.");

                if (!AllLinksAreSafe(content, propertyName: null))
                    throw new BusinessException($"Section '{section.Title}' contains an invalid link or image.");
            }
        }
    }

    private static bool AllLinksAreSafe(JsonElement element, string? propertyName)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                return element.EnumerateObject().All(p => AllLinksAreSafe(p.Value, p.Name));

            case JsonValueKind.Array:
                return element.EnumerateArray().All(item => AllLinksAreSafe(item, propertyName));

            case JsonValueKind.String:
                var isLink = propertyName is not null
                             && (propertyName.EndsWith("Url", StringComparison.OrdinalIgnoreCase)
                                 || propertyName.Equals("website", StringComparison.OrdinalIgnoreCase)
                                 || propertyName.Equals("images", StringComparison.OrdinalIgnoreCase));
                return !isLink || UrlValidator.IsSafe(element.GetString());

            default:
                return true;
        }
    }

    public Task<List<FormField>> GetFormFieldsAsync(int eventId, int organizationId) =>
        _repository.GetFormFieldsAsync(eventId, organizationId);

    public Task SaveFormFieldsAsync(int eventId, int organizationId, List<FormField> fields)
    {
        if (fields.Count > MaxFields)
            throw new BusinessException($"A form can have at most {MaxFields} fields.");

        var errors = new Dictionary<string, string>();

        for (var i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            field.SortOrder = i + 1;
            var error = CleanAndValidateField(field);
            if (error is not null)
                errors[$"field{i}"] = $"Field {i + 1}: {error}";
        }

        if (errors.Count > 0)
            throw new BusinessException(string.Join(" ", errors.Values), errors);

        var json = JsonSerializer.Serialize(fields, JsonOptions);
        return _repository.SaveFormFieldsAsync(eventId, organizationId, json);
    }

    private static string? CleanAndValidateField(FormField field)
    {
        field.Label = field.Label?.Trim() ?? string.Empty;
        field.Placeholder = TrimTo(field.Placeholder, 200);

        if (field.Label.Length is 0 or > 150)
            return "label is required (max 150 characters).";

        if (!FieldTypes.All.Contains(field.FieldType))
            return "unknown field type.";

        if (FieldTypes.ChoiceTypes.Contains(field.FieldType))
        {
            field.Options = field.Options
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Select(o => o.Trim())
                .ToList();

            if (field.Options.Count == 0)
                return $"'{field.Label}' needs at least one option.";
            if (field.Options.Count > MaxOptions)
                return $"'{field.Label}' can have at most {MaxOptions} options.";
            if (field.Options.Any(o => o.Length > 100 || o.Contains(';')))
                return $"options of '{field.Label}' must be under 100 characters and cannot contain ';'.";
            if (field.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != field.Options.Count)
                return $"'{field.Label}' has duplicate options.";
        }
        else
        {
            field.Options = new List<string>();
        }

        if (!FieldTypes.TextTypes.Contains(field.FieldType))
        {
            field.MinLength = null;
            field.MaxLength = null;
        }
        else if (field.MinLength < 0 || field.MaxLength < 1 || field.MinLength > field.MaxLength || field.MaxLength > 2000)
        {
            return $"length limits of '{field.Label}' are not valid.";
        }

        if (field.FieldType != FieldTypes.Number)
        {
            field.MinValue = null;
            field.MaxValue = null;
        }
        else if (field.MinValue > field.MaxValue)
        {
            return $"minimum value of '{field.Label}' is greater than the maximum.";
        }

        return null;
    }

    public Task<List<TicketCategory>> GetTicketCategoriesAsync(int eventId, int organizationId) =>
        _repository.GetTicketCategoriesAsync(eventId, organizationId);

    public Task SaveTicketCategoriesAsync(int eventId, int organizationId, List<TicketCategory> categories)
    {
        if (categories.Count == 0)
            throw new BusinessException("Add at least one ticket category.");

        if (categories.Count > MaxTicketCategories)
            throw new BusinessException($"You can add at most {MaxTicketCategories} ticket categories.");

        for (var i = 0; i < categories.Count; i++)
        {
            var category = categories[i];
            category.SortOrder = i + 1;
            category.Name = category.Name?.Trim() ?? string.Empty;
            category.Description = TrimTo(category.Description, 300);

            if (category.Name.Length is 0 or > 100)
                throw new BusinessException($"Ticket {i + 1}: name is required (max 100 characters).");

            if (category.Quantity is < 1 or > 100_000)
                throw new BusinessException($"Ticket '{category.Name}': quantity must be between 1 and 100000.");
        }

        if (categories.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != categories.Count)
            throw new BusinessException("Ticket category names must be unique.");

        var json = JsonSerializer.Serialize(categories, JsonOptions);
        return _repository.SaveTicketCategoriesAsync(eventId, organizationId, json);
    }

    private static string? TrimTo(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value.Trim();
        return value.Length > maxLength ? value[..maxLength] : value;
    }
}
