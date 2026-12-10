namespace EventPlatform.Models.Dtos;

public class RegistrationRequest
{
    public int TicketCategoryId { get; set; }
    public List<AnswerInput> Answers { get; set; } = new();
}

public class AnswerInput
{
    public int FormFieldId { get; set; }

    public string? Value { get; set; }
}

public class RegistrationResult
{
    public string RegistrationCode { get; set; } = string.Empty;
}

public class RegistrationFilter
{
    public string? Search { get; set; }
    public int? TicketCategoryId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class RegistrationConfirmation
{
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime RegisteredOn { get; set; }
    public string TicketCategoryName { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string EventSlug { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string? VenueName { get; set; }
    public string? VenueAddress { get; set; }
    public string? City { get; set; }
    public string? OnlineLink { get; set; }
    public string? OrganizationName { get; set; }
}
