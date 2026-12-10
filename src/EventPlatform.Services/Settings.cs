namespace EventPlatform.Services;

public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "EventPlatform";
    public string Audience { get; set; } = "EventPlatformUsers";
    public int ExpiryMinutes { get; set; } = 480;
}

public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
    public string FromEmail { get; set; } = "no-reply@eventhub.local";
    public string FromName { get; set; } = "EventHub";
}

public class AppSettings
{
    public string PublicBaseUrl { get; set; } = "https://localhost:7001";
}
