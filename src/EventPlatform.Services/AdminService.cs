using EventPlatform.Data.Repositories;
using EventPlatform.Models.Dtos;

namespace EventPlatform.Services;

public interface IAdminService
{
    Task<AdminOverview> GetOverviewAsync();
    Task SetOrganizationActiveAsync(int organizationId, bool isActive);
    Task SetEventTakenDownAsync(int eventId, bool isTakenDown);
}

public class AdminService : IAdminService
{
    private readonly IOrganizationRepository _organizations;
    private readonly IEventRepository _events;

    public AdminService(IOrganizationRepository organizations, IEventRepository events)
    {
        _organizations = organizations;
        _events = events;
    }

    public Task<AdminOverview> GetOverviewAsync() => _organizations.GetAdminOverviewAsync();

    public Task SetOrganizationActiveAsync(int organizationId, bool isActive) =>
        _organizations.SetActiveAsync(organizationId, isActive);

    public Task SetEventTakenDownAsync(int eventId, bool isTakenDown) =>
        _events.SetTakenDownAsync(eventId, isTakenDown);
}
