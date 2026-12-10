using EventPlatform.Data.Infrastructure;
using EventPlatform.Data.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventPlatform.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEventPlatformServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings__DefaultConnection is not set. Copy .env.example to .env and fill it in.");

        services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));

        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.Configure<SmtpSettings>(configuration.GetSection("Smtp"));
        services.Configure<AppSettings>(configuration.GetSection("App"));

        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBuilderRepository, BuilderRepository>();
        services.AddScoped<IRegistrationRepository, RegistrationRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBuilderService, BuilderService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
