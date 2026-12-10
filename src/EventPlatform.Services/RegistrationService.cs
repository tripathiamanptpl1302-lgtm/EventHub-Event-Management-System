using System.Net;
using System.Text;
using System.Text.Json;
using EventPlatform.Data.Repositories;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;
using EventPlatform.Services.Helpers;
using EventPlatform.Services.Validation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventPlatform.Services;

public interface IRegistrationService
{
    Task<RegistrationConfirmation> RegisterAsync(string slug, RegistrationRequest request);
    Task<RegistrationConfirmation?> GetConfirmationAsync(string slug, string code);
    Task<List<Registration>> SearchAsync(int eventId, int organizationId, RegistrationFilter filter);
    Task<Registration> GetDetailsAsync(int registrationId, int organizationId);
    Task<byte[]> ExportCsvAsync(int eventId, int organizationId, RegistrationFilter filter);
}

public class RegistrationService : IRegistrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IEventService _eventService;
    private readonly IBuilderRepository _builder;
    private readonly IRegistrationRepository _registrations;
    private readonly IEmailSender _emailSender;
    private readonly AppSettings _appSettings;
    private readonly ILogger<RegistrationService> _logger;

    public RegistrationService(
        IEventService eventService,
        IBuilderRepository builder,
        IRegistrationRepository registrations,
        IEmailSender emailSender,
        IOptions<AppSettings> appSettings,
        ILogger<RegistrationService> logger)
    {
        _eventService = eventService;
        _builder = builder;
        _registrations = registrations;
        _emailSender = emailSender;
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    public async Task<RegistrationConfirmation> RegisterAsync(string slug, RegistrationRequest request)
    {
        var page = await _eventService.GetPublicPageAsync(slug)
                   ?? throw new NotFoundException("Event not found.");

        if (!page.Registration.IsOpen)
            throw new BusinessException(page.Registration.Message);

        if (page.TicketCategories.All(c => c.TicketCategoryId != request.TicketCategoryId))
            throw new BusinessException("Please choose a ticket category.",
                new Dictionary<string, string> { ["ticketCategoryId"] = "Please choose a ticket category." });

        var answers = new Dictionary<int, string?>();
        foreach (var answer in request.Answers)
            answers[answer.FormFieldId] = answer.Value;

        var errors = FormAnswerValidator.Validate(page.FormFields, answers, page.Event.EventId);
        if (errors.Count > 0)
            throw new BusinessException("Please fix the highlighted fields.", errors);

        string? SystemValue(string key)
        {
            var field = page.FormFields.FirstOrDefault(f => f.SystemKey == key);
            if (field is null)
                return null;
            var value = FormAnswerValidator.Normalize(field, answers.GetValueOrDefault(field.FormFieldId));
            return value.Length == 0 ? null : value;
        }

        var fullName = SystemValue(SystemFieldKeys.FullName)
                       ?? throw new BusinessException("Full name is required.");
        var email = SystemValue(SystemFieldKeys.Email)?.ToLowerInvariant()
                    ?? throw new BusinessException("Email is required.");
        var phone = SystemValue(SystemFieldKeys.Phone);

        var customAnswers = page.FormFields
            .Where(f => f.SystemKey is null)
            .Select(f => new { formFieldId = f.FormFieldId, value = FormAnswerValidator.Normalize(f, answers.GetValueOrDefault(f.FormFieldId)) })
            .Where(a => a.value.Length > 0)
            .ToList();

        var code = RegistrationCodeGenerator.Create();

        await _registrations.InsertAsync(
            page.Event.EventId, request.TicketCategoryId, code, fullName, email, phone,
            JsonSerializer.Serialize(customAnswers, JsonOptions));

        var confirmation = await _registrations.GetByCodeAsync(code)
                           ?? throw new InvalidOperationException("Registration was saved but could not be read back.");

        await TrySendConfirmationEmailAsync(confirmation);
        return confirmation;
    }

    public async Task<RegistrationConfirmation?> GetConfirmationAsync(string slug, string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 20)
            return null;

        var confirmation = await _registrations.GetByCodeAsync(code.Trim().ToUpperInvariant());
        return confirmation is not null && confirmation.EventSlug == slug ? confirmation : null;
    }

    public Task<List<Registration>> SearchAsync(int eventId, int organizationId, RegistrationFilter filter) =>
        _registrations.SearchAsync(eventId, organizationId, filter);

    public async Task<Registration> GetDetailsAsync(int registrationId, int organizationId) =>
        await _registrations.GetDetailsAsync(registrationId, organizationId)
        ?? throw new NotFoundException("Participant not found.");

    public async Task<byte[]> ExportCsvAsync(int eventId, int organizationId, RegistrationFilter filter)
    {
        var registrations = await _registrations.SearchAsync(eventId, organizationId, filter);
        var fields = await _builder.GetFormFieldsAsync(eventId, organizationId);
        var answers = await _registrations.GetAnswersByEventAsync(eventId, organizationId);

        var columns = fields
            .Where(f => f.SystemKey is null)
            .Select(f => (f.FormFieldId, f.Label, IsFile: f.FieldType == FieldTypes.File))
            .ToList();

        foreach (var orphan in answers.Where(a => columns.All(c => c.FormFieldId != a.FormFieldId))
                                      .GroupBy(a => a.FormFieldId))
        {
            columns.Add((orphan.Key, orphan.First().FieldLabel + " (removed)", false));
        }

        var answerLookup = answers.ToDictionary(a => (a.RegistrationId, a.FormFieldId), a => a.AnswerValue);

        var baseUrl = _appSettings.PublicBaseUrl.TrimEnd('/');
        string? CellValue(Registration r, (int FormFieldId, string Label, bool IsFile) column)
        {
            var value = answerLookup.GetValueOrDefault((r.RegistrationId, column.FormFieldId));
            return column.IsFile && !string.IsNullOrEmpty(value)
                ? $"{baseUrl}/Events/ParticipantFile/{eventId}?registrationId={r.RegistrationId}&fieldId={column.FormFieldId}"
                : value;
        }

        var csv = new StringBuilder();
        var header = new List<string> { "Registration ID", "Full Name", "Email", "Phone", "Ticket Category", "Registered On" };
        header.AddRange(columns.Select(c => c.Label));
        csv.AppendLine(string.Join(",", header.Select(CsvCell)));

        foreach (var r in registrations)
        {
            var row = new List<string?>
            {
                r.RegistrationCode, r.FullName, r.Email, r.Phone, r.TicketCategoryName,
                r.RegisteredOn.ToString("yyyy-MM-dd HH:mm")
            };
            row.AddRange(columns.Select(c => CellValue(r, c)));
            csv.AppendLine(string.Join(",", row.Select(CsvCell)));
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    private static string CsvCell(string? value)
    {
        value ??= string.Empty;
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private async Task TrySendConfirmationEmailAsync(RegistrationConfirmation c)
    {
        try
        {
            var baseUrl = _appSettings.PublicBaseUrl.TrimEnd('/');
            var ticketUrl = $"{baseUrl}/event/{c.EventSlug}/registered/{c.RegistrationCode}";
            var where = c.Mode == EventModes.Online
                ? $"Online: <a href=\"{Encode(c.OnlineLink)}\">{Encode(c.OnlineLink)}</a>"
                : Encode(string.Join(", ", new[] { c.VenueName, c.VenueAddress, c.City }.Where(s => !string.IsNullOrWhiteSpace(s))));

            var body = $"""
                <div style="font-family:Arial,sans-serif;max-width:560px">
                  <h2>You're registered for {Encode(c.EventTitle)}!</h2>
                  <p>Hi {Encode(c.FullName)}, thank you for registering.</p>
                  <table cellpadding="6" style="border-collapse:collapse">
                    <tr><td><b>Registration ID</b></td><td>{Encode(c.RegistrationCode)}</td></tr>
                    <tr><td><b>Ticket</b></td><td>{Encode(c.TicketCategoryName)}</td></tr>
                    <tr><td><b>Date</b></td><td>{c.EventDate:dddd, dd MMMM yyyy}</td></tr>
                    <tr><td><b>Time</b></td><td>{DateTime.Today.Add(c.StartTime):hh:mm tt} - {DateTime.Today.Add(c.EndTime):hh:mm tt}</td></tr>
                    <tr><td><b>Where</b></td><td>{where}</td></tr>
                  </table>
                  <p><a href="{Encode(ticketUrl)}">View / download your ticket (with QR code)</a></p>
                  <p style="color:#888">Organized by {Encode(c.OrganizationName)}</p>
                </div>
                """;

            await _emailSender.SendAsync(c.Email, c.FullName, $"Registration confirmed: {c.EventTitle}", body);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send confirmation email for registration {Code}", c.RegistrationCode);
        }
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
