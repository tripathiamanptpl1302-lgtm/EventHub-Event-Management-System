using EventPlatform.Data.Repositories;
using EventPlatform.Models.Common;
using EventPlatform.Models.Entities;
using EventPlatform.Services.Helpers;

namespace EventPlatform.Services;

public interface IAuthService
{
    Task<int> RegisterOrganizationAsync(Organization organization, string password);
    Task<Organization> LoginOrganizationAsync(string email, string password);
    Task<PlatformAdmin> LoginAdminAsync(string email, string password);
}

public class AuthService : IAuthService
{
    private const string InvalidLogin = "Invalid email or password.";

    private static readonly string DummyHash = PasswordHasher.Hash("dummy-password-for-timing");

    private readonly IOrganizationRepository _organizations;

    public AuthService(IOrganizationRepository organizations)
    {
        _organizations = organizations;
    }

    public async Task<int> RegisterOrganizationAsync(Organization organization, string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new BusinessException("Password must be at least 8 characters long.");

        organization.Name = organization.Name.Trim();
        organization.Email = organization.Email.Trim().ToLowerInvariant();
        organization.Phone = organization.Phone.Trim();
        organization.Description = organization.Description?.Trim();
        organization.PasswordHash = PasswordHasher.Hash(password);

        return await _organizations.InsertAsync(organization);
    }

    public async Task<Organization> LoginOrganizationAsync(string email, string password)
    {
        var organization = await _organizations.GetByEmailAsync(email.Trim().ToLowerInvariant());

        if (organization is null)
        {
            PasswordHasher.Verify(password, DummyHash);
            throw new BusinessException(InvalidLogin);
        }

        if (!PasswordHasher.Verify(password, organization.PasswordHash))
            throw new BusinessException(InvalidLogin);

        if (!organization.IsActive)
            throw new BusinessException("Your organization account has been deactivated. Please contact the platform admin.");

        return organization;
    }

    public async Task<PlatformAdmin> LoginAdminAsync(string email, string password)
    {
        var admin = await _organizations.GetAdminByEmailAsync(email.Trim().ToLowerInvariant());

        if (admin is null)
        {
            PasswordHasher.Verify(password, DummyHash);
            throw new BusinessException(InvalidLogin);
        }

        if (!PasswordHasher.Verify(password, admin.PasswordHash))
            throw new BusinessException(InvalidLogin);

        return admin;
    }
}
