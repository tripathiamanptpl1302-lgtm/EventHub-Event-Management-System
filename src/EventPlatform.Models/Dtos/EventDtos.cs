using EventPlatform.Models.Entities;

namespace EventPlatform.Models.Dtos;

public class EventPageData
{
    public Event Event { get; set; } = new();
    public LandingPage Landing { get; set; } = new();
    public List<FormField> FormFields { get; set; } = new();
    public List<TicketCategory> TicketCategories { get; set; } = new();
    public List<EventImage> Images { get; set; } = new();
    public RegistrationState Registration { get; set; } = new();
}

public class RegistrationState
{
    public bool IsOpen { get; set; }
    public string Message { get; set; } = string.Empty;
    public int SeatsRemaining { get; set; }
}

public class EventStats
{
    public int TotalRegistrations { get; set; }
    public int MaxRegistrations { get; set; }
    public int SeatsRemaining { get; set; }
    public List<CategoryStat> Categories { get; set; } = new();
    public List<DailyCount> Daily { get; set; } = new();
}

public class CategoryStat
{
    public int TicketCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int Sold { get; set; }
}

public class DailyCount
{
    public DateTime Day { get; set; }
    public int Count { get; set; }
}

public class OrganizationDashboard
{
    public int TotalEvents { get; set; }
    public int ActiveEvents { get; set; }
    public int TotalRegistrations { get; set; }
    public List<Event> UpcomingEvents { get; set; } = new();
    public List<Event> PastEvents { get; set; } = new();
    public List<Registration> RecentRegistrations { get; set; } = new();
}

public class AdminOverview
{
    public int TotalOrganizations { get; set; }
    public int ActiveOrganizations { get; set; }
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int TotalRegistrations { get; set; }
    public List<Organization> Organizations { get; set; } = new();
    public List<Event> Events { get; set; } = new();
}
