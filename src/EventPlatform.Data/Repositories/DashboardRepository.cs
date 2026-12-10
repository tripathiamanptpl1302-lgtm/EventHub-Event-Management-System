using System.Data;
using EventPlatform.Data.Infrastructure;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;
using Microsoft.Data.SqlClient;

namespace EventPlatform.Data.Repositories;

public interface IDashboardRepository
{
    Task<OrganizationDashboard> GetOrganizationSummaryAsync(int organizationId);
}

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DashboardRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<OrganizationDashboard> GetOrganizationSummaryAsync(int organizationId)
    {
        var dashboard = new OrganizationDashboard();

        await using var connection = _connectionFactory.CreateConnection();
        await using var command = new SqlCommand("dbo.usp_Dashboard_GetOrganizationSummary", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        command.Parameters.Add("@OrganizationId", SqlDbType.Int).Value = organizationId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            dashboard.TotalEvents = reader.GetInt32(reader.GetOrdinal("TotalEvents"));
            dashboard.ActiveEvents = reader.GetInt32(reader.GetOrdinal("ActiveEvents"));
            dashboard.TotalRegistrations = reader.GetInt32(reader.GetOrdinal("TotalRegistrations"));
        }

        await reader.NextResultAsync();
        while (await reader.ReadAsync())
            dashboard.UpcomingEvents.Add(ReadEventSummary(reader));

        await reader.NextResultAsync();
        while (await reader.ReadAsync())
            dashboard.PastEvents.Add(ReadEventSummary(reader));

        await reader.NextResultAsync();
        while (await reader.ReadAsync())
        {
            dashboard.RecentRegistrations.Add(new Registration
            {
                RegistrationId = reader.GetInt32(reader.GetOrdinal("RegistrationId")),
                RegistrationCode = reader.GetString(reader.GetOrdinal("RegistrationCode")),
                EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                RegisteredOn = reader.GetDateTime(reader.GetOrdinal("RegisteredOn")),
                EventTitle = reader.GetString(reader.GetOrdinal("EventTitle")),
                TicketCategoryName = reader.GetString(reader.GetOrdinal("TicketCategoryName"))
            });
        }

        return dashboard;
    }

    private static Event ReadEventSummary(SqlDataReader reader) => new()
    {
        EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
        Title = reader.GetString(reader.GetOrdinal("Title")),
        Slug = reader.GetString(reader.GetOrdinal("Slug")),
        EventDate = reader.GetDateTime(reader.GetOrdinal("EventDate")),
        StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
        Status = reader.GetString(reader.GetOrdinal("Status")),
        MaxRegistrations = reader.GetInt32(reader.GetOrdinal("MaxRegistrations")),
        TotalRegistrations = reader.GetInt32(reader.GetOrdinal("TotalRegistrations"))
    };
}
