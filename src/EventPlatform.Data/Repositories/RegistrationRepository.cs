using EventPlatform.Data.Infrastructure;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;

namespace EventPlatform.Data.Repositories;

public interface IRegistrationRepository
{
    Task<int> InsertAsync(int eventId, int ticketCategoryId, string code, string fullName, string email, string? phone, string answersJson);
    Task<List<Registration>> SearchAsync(int eventId, int organizationId, RegistrationFilter filter);
    Task<Registration?> GetDetailsAsync(int registrationId, int organizationId);
    Task<List<RegistrationAnswer>> GetAnswersByEventAsync(int eventId, int organizationId);
    Task<RegistrationConfirmation?> GetByCodeAsync(string code);
}

public class RegistrationRepository : RepositoryBase, IRegistrationRepository
{
    public RegistrationRepository(IDbConnectionFactory connectionFactory) : base(connectionFactory) { }

    public Task<int> InsertAsync(int eventId, int ticketCategoryId, string code, string fullName, string email, string? phone, string answersJson) =>
        ExecuteScalarAsync<int>("dbo.usp_Registration_Insert", new
        {
            EventId = eventId,
            TicketCategoryId = ticketCategoryId,
            RegistrationCode = code,
            FullName = fullName,
            Email = email,
            Phone = phone,
            AnswersJson = answersJson
        });

    public Task<List<Registration>> SearchAsync(int eventId, int organizationId, RegistrationFilter filter) =>
        QueryAsync<Registration>("dbo.usp_Registration_Search", new
        {
            EventId = eventId,
            OrganizationId = organizationId,
            Search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim(),
            filter.TicketCategoryId,
            FromDate = filter.FromDate?.Date,
            ToDate = filter.ToDate?.Date
        });

    public Task<Registration?> GetDetailsAsync(int registrationId, int organizationId) =>
        QueryMultipleAsync("dbo.usp_Registration_GetDetails",
            new { RegistrationId = registrationId, OrganizationId = organizationId },
            async grid =>
            {
                var registration = await grid.ReadFirstOrDefaultAsync<Registration>();
                if (registration is null)
                    return null;

                registration.Answers = (await grid.ReadAsync<RegistrationAnswer>()).ToList();
                return registration;
            });

    public Task<List<RegistrationAnswer>> GetAnswersByEventAsync(int eventId, int organizationId) =>
        QueryAsync<RegistrationAnswer>("dbo.usp_Registration_GetAnswersByEvent", new { EventId = eventId, OrganizationId = organizationId });

    public Task<RegistrationConfirmation?> GetByCodeAsync(string code) =>
        QuerySingleOrDefaultAsync<RegistrationConfirmation>("dbo.usp_Registration_GetByCode", new { RegistrationCode = code });
}
