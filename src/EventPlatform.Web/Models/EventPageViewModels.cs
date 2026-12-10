using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;

namespace EventPlatform.Web.Models;

public class PublishViewModel
{
    public Event Event { get; set; } = new();
    public EventPageData Page { get; set; } = new();
    public string PublicUrl { get; set; } = string.Empty;
}

public class ManageEventViewModel
{
    public Event Event { get; set; } = new();
    public EventStats Stats { get; set; } = new();
    public List<Registration> Participants { get; set; } = new();
    public RegistrationFilter Filter { get; set; } = new();
    public string PublicUrl { get; set; } = string.Empty;
}
