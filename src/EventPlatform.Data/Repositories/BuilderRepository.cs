using EventPlatform.Data.Infrastructure;
using EventPlatform.Models.Entities;

namespace EventPlatform.Data.Repositories;

public interface IBuilderRepository
{
    Task<LandingPage> GetLandingAsync(int eventId, int organizationId);
    Task SaveLandingAsync(int eventId, int organizationId, LandingPage landing, string sectionsJson);
    Task<List<FormField>> GetFormFieldsAsync(int eventId, int organizationId);
    Task SaveFormFieldsAsync(int eventId, int organizationId, string fieldsJson);
    Task<List<TicketCategory>> GetTicketCategoriesAsync(int eventId, int organizationId);
    Task SaveTicketCategoriesAsync(int eventId, int organizationId, string categoriesJson);
}

public class BuilderRepository : RepositoryBase, IBuilderRepository
{
    public BuilderRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<LandingPage> GetLandingAsync(int eventId, int organizationId) =>
        QueryMultipleAsync("dbo.usp_Landing_Get",
            new { EventId = eventId, OrganizationId = organizationId },
            async grid =>
            {
                var landing = await grid.ReadFirstOrDefaultAsync<LandingPage>() ?? new LandingPage { EventId = eventId };
                landing.Sections = (await grid.ReadAsync<LandingSection>()).ToList();
                return landing;
            });

    public Task SaveLandingAsync(int eventId, int organizationId, LandingPage landing, string sectionsJson) =>
        ExecuteAsync("dbo.usp_Landing_Save", new
        {
            EventId = eventId,
            OrganizationId = organizationId,
            landing.TemplateKey,
            landing.HeroHeading,
            landing.HeroSubheading,
            landing.BannerUrl,
            landing.HighlightsJson,
            landing.PrimaryColor,
            landing.BackgroundColor,
            landing.TextColor,
            landing.FontFamily,
            SectionsJson = sectionsJson
        });

    public Task<List<FormField>> GetFormFieldsAsync(int eventId, int organizationId) =>
        QueryAsync<FormField>("dbo.usp_FormField_GetByEvent", new { EventId = eventId, OrganizationId = organizationId });

    public Task SaveFormFieldsAsync(int eventId, int organizationId, string fieldsJson) =>
        ExecuteAsync("dbo.usp_FormField_SaveAll", new { EventId = eventId, OrganizationId = organizationId, FieldsJson = fieldsJson });

    public Task<List<TicketCategory>> GetTicketCategoriesAsync(int eventId, int organizationId) =>
        QueryAsync<TicketCategory>("dbo.usp_TicketCategory_GetByEvent", new { EventId = eventId, OrganizationId = organizationId });

    public Task SaveTicketCategoriesAsync(int eventId, int organizationId, string categoriesJson) =>
        ExecuteAsync("dbo.usp_TicketCategory_SaveAll", new { EventId = eventId, OrganizationId = organizationId, CategoriesJson = categoriesJson });
}
