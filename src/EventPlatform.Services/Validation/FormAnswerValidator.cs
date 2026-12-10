using System.Globalization;
using System.Text.RegularExpressions;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Entities;

namespace EventPlatform.Services.Validation;

public static class FormAnswerValidator
{
    public const char ChoiceSeparator = ';';
    private const int DefaultShortMax = 200;
    private const int DefaultLongMax = 2000;

    public static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    public static readonly Regex PhoneRegex = new(@"^\+?[0-9][0-9\s-]{6,18}$");

    private static readonly Regex FileKeyRegex = new(@"^e(\d+)/[a-f0-9]{32}\.(pdf|jpg|jpeg|png|doc|docx)\z");

    public static bool IsValidFileKey(string? key, int eventId)
    {
        if (string.IsNullOrEmpty(key))
            return false;

        var match = FileKeyRegex.Match(key);
        return match.Success && match.Groups[1].Value == eventId.ToString(CultureInfo.InvariantCulture);
    }

    public static Dictionary<string, string> Validate(IEnumerable<FormField> fields, IReadOnlyDictionary<int, string?> answers, int eventId = 0)
    {
        var errors = new Dictionary<string, string>();

        foreach (var field in fields)
        {
            answers.TryGetValue(field.FormFieldId, out var raw);
            var value = raw?.Trim() ?? string.Empty;
            var key = field.FormFieldId.ToString(CultureInfo.InvariantCulture);

            if (value.Length == 0)
            {
                if (field.IsRequired)
                    errors[key] = $"{field.Label} is required.";
                continue;
            }

            var error = ValidateValue(field, value, eventId);
            if (error is not null)
                errors[key] = error;
        }

        return errors;
    }

    public static List<string> SplitChoices(string value) =>
        value.Split(ChoiceSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public static string Normalize(FormField field, string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        return field.FieldType == FieldTypes.Checkbox
            ? string.Join("; ", SplitChoices(trimmed))
            : trimmed;
    }

    private static string? ValidateValue(FormField field, string value, int eventId)
    {
        switch (field.FieldType)
        {
            case FieldTypes.File:
                return IsValidFileKey(value, eventId) ? null : $"Please upload the file for {field.Label} again.";

            case FieldTypes.Email when !EmailRegex.IsMatch(value):
                return $"{field.Label} must be a valid email address.";

            case FieldTypes.Phone when !PhoneRegex.IsMatch(value):
                return $"{field.Label} must be a valid phone number.";

            case FieldTypes.Number:
                if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                    return $"{field.Label} must be a number.";
                if (field.MinValue.HasValue && number < field.MinValue.Value)
                    return $"{field.Label} must be at least {field.MinValue.Value:0.##}.";
                if (field.MaxValue.HasValue && number > field.MaxValue.Value)
                    return $"{field.Label} must be at most {field.MaxValue.Value:0.##}.";
                return null;

            case FieldTypes.Date:
                return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                    ? null
                    : $"{field.Label} must be a valid date.";

            case FieldTypes.Dropdown:
            case FieldTypes.Radio:
                return field.Options.Contains(value) ? null : $"Please choose a valid option for {field.Label}.";

            case FieldTypes.Checkbox:
                var selected = SplitChoices(value);
                return selected.Count > 0 && selected.All(field.Options.Contains)
                    ? null
                    : $"Please choose valid options for {field.Label}.";
        }

        if (FieldTypes.TextTypes.Contains(field.FieldType))
        {
            var max = field.MaxLength ?? (field.FieldType == FieldTypes.LongText ? DefaultLongMax : DefaultShortMax);
            if (field.MinLength.HasValue && value.Length < field.MinLength.Value)
                return $"{field.Label} must be at least {field.MinLength.Value} characters.";
            if (value.Length > max)
                return $"{field.Label} must be at most {max} characters.";
        }

        return null;
    }
}
