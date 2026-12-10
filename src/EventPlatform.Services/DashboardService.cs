using EventPlatform.Data.Repositories;
using EventPlatform.Models.Dtos;

namespace EventPlatform.Services;

public interface IDashboardService
{
    Task<OrganizationDashboard> GetOrganizationDashboardAsync(int organizationId);
}

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _repository;

    public DashboardService(IDashboardRepository repository)
    {
        _repository = repository;
    }

    public Task<OrganizationDashboard> GetOrganizationDashboardAsync(int organizationId) =>
        _repository.GetOrganizationSummaryAsync(organizationId);
}
