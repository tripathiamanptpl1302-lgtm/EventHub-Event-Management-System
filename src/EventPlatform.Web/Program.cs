using System;
using System.Threading.RateLimiting;
using EventPlatform.Models.Constants;
using EventPlatform.Services;
using EventPlatform.Services.Helpers;
using EventPlatform.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

EnvFileLoader.LoadNearest();

var builder = WebApplication.CreateBuilder(args);

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? new JwtSettings();

if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt__Key is missing or invalid. Configure a key of at least 32 characters in .env.");
}

if (string.IsNullOrWhiteSpace(jwt.Issuer))
{
    throw new InvalidOperationException(
        "Jwt__Issuer is missing. Please configure it in .env.");
}

if (string.IsNullOrWhiteSpace(jwt.Audience))
{
    throw new InvalidOperationException(
        "Jwt__Audience is missing. Please configure it in .env.");
}

Console.WriteLine("========== JWT CONFIGURATION ==========");
Console.WriteLine($"JWT Key Found     : {!string.IsNullOrWhiteSpace(jwt.Key)}");
Console.WriteLine($"JWT Key Length    : {jwt.Key.Length}");
Console.WriteLine($"JWT Issuer Found  : {!string.IsNullOrWhiteSpace(jwt.Issuer)}");
Console.WriteLine($"JWT Audience Found: {!string.IsNullOrWhiteSpace(jwt.Audience)}");
Console.WriteLine("=======================================");

builder.Services.AddEventPlatformServices(builder.Configuration);

builder.Services.AddScoped<FileStorageService>();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    options.Filters.Add<WebExceptionFilter>();
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;

        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(WebPolicies.PublicUpload, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public static class WebPolicies
{
    public const string PublicUpload = "PublicUpload";
}
