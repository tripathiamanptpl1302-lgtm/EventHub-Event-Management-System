namespace EventPlatform.Models.Entities;

public class Registration
{
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public int EventId { get; set; }
    public int TicketCategoryId { get; set; }
    public string? TicketCategoryName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime RegisteredOn { get; set; }
    public string? EventTitle { get; set; }

    public List<RegistrationAnswer> Answers { get; set; } = new();
}

public class RegistrationAnswer
{
    public int RegistrationId { get; set; }
    public int FormFieldId { get; set; }
    public string FieldLabel { get; set; } = string.Empty;
    public string? AnswerValue { get; set; }

    public string? FieldType { get; set; }
}
