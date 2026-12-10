using EventPlatform.Data.Infrastructure;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;

namespace EventPlatform.Data.Repositories;

public interface IOrganizationRepository
{
    Task<int> InsertAsync(Organization organization);
    Task<Organization?> GetByEmailAsync(string email);
    Task<Organization?> GetByIdAsync(int organizationId);
    Task SetActiveAsync(int organizationId, bool isActive);
    Task<PlatformAdmin?> GetAdminByEmailAsync(string email);
    Task<AdminOverview> GetAdminOverviewAsync();
}

public class OrganizationRepository : RepositoryBase, IOrganizationRepository
{
    public OrganizationRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<int> InsertAsync(Organization organization) =>
        ExecuteScalarAsync<int>("dbo.usp_Organization_Insert", new
        {
            organization.Name,
            organization.Email,
            organization.Phone,
            organization.PasswordHash,
            organization.LogoUrl,
            organization.Description
        });

    public Task<Organization?> GetByEmailAsync(string email) =>
        QuerySingleOrDefaultAsync<Organization>("dbo.usp_Organization_GetByEmail", new { Email = email });

    public Task<Organization?> GetByIdAsync(int organizationId) =>
        QuerySingleOrDefaultAsync<Organization>("dbo.usp_Organization_GetById", new { OrganizationId = organizationId });

    public Task SetActiveAsync(int organizationId, bool isActive) =>
        ExecuteAsync("dbo.usp_Organization_SetActive", new { OrganizationId = organizationId, IsActive = isActive });

    public Task<PlatformAdmin?> GetAdminByEmailAsync(string email) =>
        QuerySingleOrDefaultAsync<PlatformAdmin>("dbo.usp_Admin_GetByEmail", new { Email = email });

    public Task<AdminOverview> GetAdminOverviewAsync() =>
        QueryMultipleAsync("dbo.usp_Admin_GetOverview", null, async grid =>
        {
            var overview = await grid.ReadSingleAsync<AdminOverview>();
            overview.Organizations = (await grid.ReadAsync<Organization>()).ToList();
            overview.Events = (await grid.ReadAsync<Event>()).ToList();
            return overview;
        });
}
