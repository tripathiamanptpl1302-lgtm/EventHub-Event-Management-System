namespace EventPlatform.Models.Entities;

public class Organization
{
    public int OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedOn { get; set; }

    public int EventCount { get; set; }
    public int RegistrationCount { get; set; }
}

public class PlatformAdmin
{
    public int AdminId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
}

public class EventImage
{
    public int ImageId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
}

public class EventCategory
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
}
