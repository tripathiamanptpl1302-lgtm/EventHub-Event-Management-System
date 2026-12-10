namespace EventPlatform.Models.Entities;

public class Event
{
    public int EventId { get; set; }
    public int OrganizationId { get; set; }
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }

    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    public DateTime EventStartAt { get; set; }
    public DateTime EventEndAt { get; set; }

    public string Mode { get; set; } = "Offline";
    public string? VenueName { get; set; }
    public string? VenueAddress { get; set; }
    public string? City { get; set; }
    public string? OnlineLink { get; set; }

    public string OrganizerName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string? ContactPhone { get; set; }

    public string? BannerUrl { get; set; }
    public string? LogoUrl { get; set; }
    public string? PromoVideoUrl { get; set; }

    public int MaxRegistrations { get; set; }
    public DateTime? RegistrationStart { get; set; }
    public DateTime? RegistrationEnd { get; set; }

    public string Status { get; set; } = "Draft";
    public bool RegistrationsClosed { get; set; }
    public bool IsTakenDown { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? UpdatedOn { get; set; }

    public string? CategoryName { get; set; }
    public string? OrganizationName { get; set; }
    public string? OrganizationLogoUrl { get; set; }
    public int TotalRegistrations { get; set; }
}
