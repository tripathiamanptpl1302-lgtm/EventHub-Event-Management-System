using EventPlatform.Data.Repositories;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;
using EventPlatform.Services.Helpers;
using EventPlatform.Services.Validation;

namespace EventPlatform.Services;

public interface IEventService
{
    Task<List<EventCategory>> GetCategoriesAsync();
    Task<List<Event>> GetMyEventsAsync(int organizationId);

    Task<Event> GetOwnedAsync(int eventId, int organizationId);

    Task<int> CreateAsync(int organizationId, Event ev);
    Task UpdateAsync(int organizationId, Event ev);
    Task UpdateSlugAsync(int eventId, int organizationId, string slug);
    Task ChangeStatusAsync(int eventId, int organizationId, string action);
    Task DeleteAsync(int eventId, int organizationId);
    Task<EventStats> GetStatsAsync(int eventId, int organizationId);

    Task<EventPageData?> GetPublicPageAsync(string slug);

    Task<EventPageData> GetPreviewPageAsync(int eventId, int organizationId);

    Task<List<EventImage>> GetImagesAsync(int eventId, int organizationId);
    Task AddImageAsync(int eventId, int organizationId, string imageUrl);
    Task DeleteImageAsync(int imageId, int eventId, int organizationId);
}

public class EventService : IEventService
{
    private readonly IEventRepository _events;

    public EventService(IEventRepository events)
    {
        _events = events;
    }

    public Task<List<EventCategory>> GetCategoriesAsync() => _events.GetCategoriesAsync();

    public Task<List<Event>> GetMyEventsAsync(int organizationId) => _events.GetByOrganizationAsync(organizationId);

    public async Task<Event> GetOwnedAsync(int eventId, int organizationId) =>
        await _events.GetForOrganizationAsync(eventId, organizationId)
        ?? throw new NotFoundException("Event not found.");

    public async Task<int> CreateAsync(int organizationId, Event ev)
    {
        Normalize(ev);
        Validate(ev, isNew: true, DateTime.Now);

        ev.OrganizationId = organizationId;
        ev.Slug = await CreateUniqueSlugAsync(ev.Title);

        return await _events.InsertAsync(ev);
    }

    public async Task UpdateAsync(int organizationId, Event ev)
    {
        Normalize(ev);
        Validate(ev, isNew: false, DateTime.Now);

        ev.OrganizationId = organizationId;
        await _events.UpdateAsync(ev);
    }

    public async Task UpdateSlugAsync(int eventId, int organizationId, string slug)
    {
        slug = (slug ?? string.Empty).Trim().ToLowerInvariant();

        if (!SlugHelper.IsValid(slug))
            throw new BusinessException("The link can only contain lowercase letters, numbers and single dashes (e.g. techfest-2027).");

        await _events.UpdateSlugAsync(eventId, organizationId, slug);
    }

    public Task ChangeStatusAsync(int eventId, int organizationId, string action)
    {
        if (!EventActions.All.Contains(action))
            throw new BusinessException("Unknown action.");

        return _events.ChangeStatusAsync(eventId, organizationId, action);
    }

    public Task DeleteAsync(int eventId, int organizationId) => _events.DeleteAsync(eventId, organizationId);

    public Task<EventStats> GetStatsAsync(int eventId, int organizationId) => _events.GetStatsAsync(eventId, organizationId);

    public async Task<EventPageData?> GetPublicPageAsync(string slug)
    {
        if (!SlugHelper.IsValid(slug))
            return null;

        var page = await _events.GetPageDataAsync(slug, null, null);
        if (page is null)
            return null;

        page.Event.OnlineLink = null;
        page.Registration = RegistrationStateCalculator.Calculate(page.Event, page.TicketCategories, DateTime.Now);
        return page;
    }

    public async Task<EventPageData> GetPreviewPageAsync(int eventId, int organizationId)
    {
        var page = await _events.GetPageDataAsync(null, eventId, organizationId)
                   ?? throw new NotFoundException("Event not found.");

        page.Registration = RegistrationStateCalculator.Calculate(page.Event, page.TicketCategories, DateTime.Now);
        return page;
    }

    public Task<List<EventImage>> GetImagesAsync(int eventId, int organizationId) =>
        _events.GetImagesAsync(eventId, organizationId);

    public async Task AddImageAsync(int eventId, int organizationId, string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !UrlValidator.IsSafe(imageUrl))
            throw new BusinessException("Invalid image link.");

        await _events.AddImageAsync(eventId, organizationId, imageUrl);
    }

    public Task DeleteImageAsync(int imageId, int eventId, int organizationId) =>
        _events.DeleteImageAsync(imageId, eventId, organizationId);

    private async Task<string> CreateUniqueSlugAsync(string title)
    {
        var baseSlug = SlugHelper.Generate(title);
        var slug = baseSlug;
        var counter = 2;

        while (await _events.SlugExistsAsync(slug))
        {
            var suffix = "-" + counter++;
            var maxBase = SlugHelper.MaxLength - suffix.Length;
            slug = (baseSlug.Length > maxBase ? baseSlug[..maxBase].TrimEnd('-') : baseSlug) + suffix;
        }

        return slug;
    }

    private static void Normalize(Event ev)
    {
        ev.Title = ev.Title.Trim();
        ev.Description = string.IsNullOrWhiteSpace(ev.Description) ? null : ev.Description.Trim();
        ev.OrganizerName = ev.OrganizerName.Trim();
        ev.ContactEmail = ev.ContactEmail.Trim();
        ev.EventDate = ev.EventDate.Date;

        if (ev.Mode == EventModes.Online)
        {
            ev.VenueName = ev.VenueAddress = ev.City = null;
        }
        else
        {
            ev.OnlineLink = null;
        }
    }

    public static void Validate(Event ev, bool isNew, DateTime now)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(ev.Title) || ev.Title.Length > 200)
            errors[nameof(Event.Title)] = "Event name is required (max 200 characters).";

        if (ev.CategoryId <= 0)
            errors[nameof(Event.CategoryId)] = "Please choose a category.";

        if (!EventModes.All.Contains(ev.Mode))
            errors[nameof(Event.Mode)] = "Please choose online or offline.";
        else if (ev.Mode == EventModes.Offline && string.IsNullOrWhiteSpace(ev.VenueName))
            errors[nameof(Event.VenueName)] = "Venue is required for an offline event.";
        else if (ev.Mode == EventModes.Online && !UrlValidator.IsHttpUrl(ev.OnlineLink))
            errors[nameof(Event.OnlineLink)] = "A valid meeting link (https://...) is required for an online event.";

        if (ev.EndTime <= ev.StartTime)
            errors[nameof(Event.EndTime)] = "End time must be after the start time.";

        var eventStart = ev.EventDate.Date + ev.StartTime;
        var eventEnd = ev.EventDate.Date + ev.EndTime;

        if (isNew && eventStart <= now)
            errors[nameof(Event.EventDate)] = "The event must start in the future.";

        if (ev.MaxRegistrations is < 1 or > 100_000)
            errors[nameof(Event.MaxRegistrations)] = "Maximum registrations must be between 1 and 100000.";

        if (ev.RegistrationStart.HasValue && ev.RegistrationEnd.HasValue && ev.RegistrationEnd <= ev.RegistrationStart)
            errors[nameof(Event.RegistrationEnd)] = "Registration end must be after registration start.";
        else if (ev.RegistrationEnd.HasValue && ev.RegistrationEnd > eventEnd)
            errors[nameof(Event.RegistrationEnd)] = "Registrations must close before the event ends.";

        if (string.IsNullOrWhiteSpace(ev.OrganizerName))
            errors[nameof(Event.OrganizerName)] = "Organizer name is required.";

        if (string.IsNullOrWhiteSpace(ev.ContactEmail) || !FormAnswerValidator.EmailRegex.IsMatch(ev.ContactEmail))
            errors[nameof(Event.ContactEmail)] = "A valid contact email is required.";

        if (!string.IsNullOrWhiteSpace(ev.ContactPhone) && !FormAnswerValidator.PhoneRegex.IsMatch(ev.ContactPhone))
            errors[nameof(Event.ContactPhone)] = "Contact phone is not valid.";

        if (!string.IsNullOrWhiteSpace(ev.PromoVideoUrl) && !UrlValidator.IsHttpUrl(ev.PromoVideoUrl))
            errors[nameof(Event.PromoVideoUrl)] = "Video link must start with http:// or https://.";

        if (!UrlValidator.IsSafe(ev.BannerUrl) || !UrlValidator.IsSafe(ev.LogoUrl))
            errors[nameof(Event.BannerUrl)] = "Invalid image link.";

        if (errors.Count > 0)
            throw new BusinessException("Please fix the highlighted fields.", errors);
    }
}
