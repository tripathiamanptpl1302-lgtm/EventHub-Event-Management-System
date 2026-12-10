using EventPlatform.Data.Infrastructure;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;

namespace EventPlatform.Data.Repositories;

public interface IEventRepository
{
    Task<List<EventCategory>> GetCategoriesAsync();
    Task<bool> SlugExistsAsync(string slug, int? excludeEventId = null);
    Task<int> InsertAsync(Event ev);
    Task UpdateAsync(Event ev);
    Task UpdateSlugAsync(int eventId, int organizationId, string slug);
    Task<Event?> GetForOrganizationAsync(int eventId, int organizationId);
    Task<List<Event>> GetByOrganizationAsync(int organizationId);
    Task ChangeStatusAsync(int eventId, int organizationId, string action);
    Task DeleteAsync(int eventId, int organizationId);
    Task SetTakenDownAsync(int eventId, bool isTakenDown);
    Task<EventPageData?> GetPageDataAsync(string? slug, int? eventId, int? organizationId);
    Task<EventStats> GetStatsAsync(int eventId, int organizationId);
    Task<List<EventImage>> GetImagesAsync(int eventId, int organizationId);
    Task<int> AddImageAsync(int eventId, int organizationId, string imageUrl);
    Task DeleteImageAsync(int imageId, int eventId, int organizationId);
}

public class EventRepository : RepositoryBase, IEventRepository
{
    public EventRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<List<EventCategory>> GetCategoriesAsync() =>
        QueryAsync<EventCategory>("dbo.usp_EventCategory_GetAll");

    public Task<bool> SlugExistsAsync(string slug, int? excludeEventId = null) =>
        ExecuteScalarAsync<bool>("dbo.usp_Event_SlugExists", new { Slug = slug, ExcludeEventId = excludeEventId });

    public Task<int> InsertAsync(Event ev) =>
        ExecuteScalarAsync<int>("dbo.usp_Event_Insert", new
        {
            ev.OrganizationId,
            ev.CategoryId,
            ev.Title,
            ev.Slug,
            ev.Description,
            EventDate = ev.EventDate.Date,
            ev.StartTime,
            ev.EndTime,
            ev.Mode,
            ev.VenueName,
            ev.VenueAddress,
            ev.City,
            ev.OnlineLink,
            ev.OrganizerName,
            ev.ContactEmail,
            ev.ContactPhone,
            ev.BannerUrl,
            ev.LogoUrl,
            ev.PromoVideoUrl,
            ev.MaxRegistrations,
            ev.RegistrationStart,
            ev.RegistrationEnd
        });

    public Task UpdateAsync(Event ev) =>
        ExecuteAsync("dbo.usp_Event_Update", new
        {
            ev.EventId,
            ev.OrganizationId,
            ev.CategoryId,
            ev.Title,
            ev.Description,
            EventDate = ev.EventDate.Date,
            ev.StartTime,
            ev.EndTime,
            ev.Mode,
            ev.VenueName,
            ev.VenueAddress,
            ev.City,
            ev.OnlineLink,
            ev.OrganizerName,
            ev.ContactEmail,
            ev.ContactPhone,
            ev.BannerUrl,
            ev.LogoUrl,
            ev.PromoVideoUrl,
            ev.MaxRegistrations,
            ev.RegistrationStart,
            ev.RegistrationEnd
        });

    public Task UpdateSlugAsync(int eventId, int organizationId, string slug) =>
        ExecuteAsync("dbo.usp_Event_UpdateSlug", new { EventId = eventId, OrganizationId = organizationId, Slug = slug });

    public Task<Event?> GetForOrganizationAsync(int eventId, int organizationId) =>
        QuerySingleOrDefaultAsync<Event>("dbo.usp_Event_GetByIdForOrganization",
            new { EventId = eventId, OrganizationId = organizationId });

    public Task<List<Event>> GetByOrganizationAsync(int organizationId) =>
        QueryAsync<Event>("dbo.usp_Event_GetByOrganization", new { OrganizationId = organizationId });

    public Task ChangeStatusAsync(int eventId, int organizationId, string action) =>
        ExecuteAsync("dbo.usp_Event_ChangeStatus", new { EventId = eventId, OrganizationId = organizationId, Action = action });

    public Task DeleteAsync(int eventId, int organizationId) =>
        ExecuteAsync("dbo.usp_Event_Delete", new { EventId = eventId, OrganizationId = organizationId });

    public Task SetTakenDownAsync(int eventId, bool isTakenDown) =>
        ExecuteAsync("dbo.usp_Event_SetTakenDown", new { EventId = eventId, IsTakenDown = isTakenDown });

    public Task<EventPageData?> GetPageDataAsync(string? slug, int? eventId, int? organizationId) =>
        QueryMultipleAsync("dbo.usp_Event_GetPageData",
            new { Slug = slug, EventId = eventId, OrganizationId = organizationId },
            async grid =>
            {
                var ev = await grid.ReadFirstOrDefaultAsync<Event>();
                if (ev is null)
                    return null;

                var landing = await grid.ReadFirstOrDefaultAsync<LandingPage>() ?? new LandingPage { EventId = ev.EventId };
                landing.Sections = (await grid.ReadAsync<LandingSection>()).ToList();

                return new EventPageData
                {
                    Event = ev,
                    Landing = landing,
                    FormFields = (await grid.ReadAsync<FormField>()).ToList(),
                    TicketCategories = (await grid.ReadAsync<TicketCategory>()).ToList(),
                    Images = (await grid.ReadAsync<EventImage>()).ToList()
                };
            });

    public Task<List<EventImage>> GetImagesAsync(int eventId, int organizationId) =>
        QueryAsync<EventImage>("dbo.usp_EventImage_GetByEvent", new { EventId = eventId, OrganizationId = organizationId });

    public Task<int> AddImageAsync(int eventId, int organizationId, string imageUrl) =>
        ExecuteScalarAsync<int>("dbo.usp_EventImage_Add", new { EventId = eventId, OrganizationId = organizationId, ImageUrl = imageUrl });

    public Task DeleteImageAsync(int imageId, int eventId, int organizationId) =>
        ExecuteAsync("dbo.usp_EventImage_Delete", new { ImageId = imageId, EventId = eventId, OrganizationId = organizationId });

    public Task<EventStats> GetStatsAsync(int eventId, int organizationId) =>
        QueryMultipleAsync("dbo.usp_Event_GetStats",
            new { EventId = eventId, OrganizationId = organizationId },
            async grid =>
            {
                var stats = await grid.ReadSingleAsync<EventStats>();
                stats.Categories = (await grid.ReadAsync<CategoryStat>()).ToList();
                stats.Daily = (await grid.ReadAsync<DailyCount>()).ToList();
                stats.SeatsRemaining = Math.Max(0, stats.MaxRegistrations - stats.TotalRegistrations);
                return stats;
            });
}
