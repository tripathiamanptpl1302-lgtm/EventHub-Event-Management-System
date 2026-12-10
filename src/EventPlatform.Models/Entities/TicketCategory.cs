namespace EventPlatform.Models.Entities;

public class TicketCategory
{
    public int TicketCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public int SortOrder { get; set; }

    public int Sold { get; set; }

    public int Remaining { get; set; }
}
