using System.ComponentModel.DataAnnotations;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventPlatform.Web.Models;

public class EventFormViewModel : IValidatableObject
{
    public int EventId { get; set; }

    [Required(ErrorMessage = "Please enter the event name.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Event name must be between 3 and 200 characters.")]
    [Display(Name = "Event name")]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "Description can be at most 4000 characters.")]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please choose the event date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Event date")]
    public DateTime? EventDate { get; set; }

    [Required(ErrorMessage = "Please enter the start time.")]
    [DataType(DataType.Time)]
    [Display(Name = "Start time")]
    public TimeSpan? StartTime { get; set; }

    [Required(ErrorMessage = "Please enter the end time.")]
    [DataType(DataType.Time)]
    [Display(Name = "End time")]
    public TimeSpan? EndTime { get; set; }

    [Required]
    public string Mode { get; set; } = EventModes.Offline;

    [StringLength(200, ErrorMessage = "Venue name can be at most 200 characters.")]
    [Display(Name = "Venue name")]
    public string? VenueName { get; set; }

    [StringLength(500)]
    [Display(Name = "Address")]
    public string? VenueAddress { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [Url(ErrorMessage = "Enter a valid link, e.g. https://meet.google.com/abc.")]
    [StringLength(300, ErrorMessage = "The link can be at most 300 characters.")]
    [Display(Name = "Meeting link")]
    public string? OnlineLink { get; set; }

    [Required(ErrorMessage = "Please enter the organizer name.")]
    [StringLength(150, ErrorMessage = "Organizer name can be at most 150 characters.")]
    [Display(Name = "Organizer name")]
    public string OrganizerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a contact email.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150, ErrorMessage = "Email can be at most 150 characters.")]
    [Display(Name = "Contact email")]
    public string ContactEmail { get; set; } = string.Empty;

    [RegularExpression(@"^\+?[0-9][0-9\s-]{6,18}$", ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Contact phone")]
    public string? ContactPhone { get; set; }

    [Url(ErrorMessage = "Enter a valid link, e.g. https://youtu.be/abc.")]
    [StringLength(300, ErrorMessage = "The link can be at most 300 characters.")]
    [Display(Name = "Promo video link (YouTube)")]
    public string? PromoVideoUrl { get; set; }

    [Range(1, 100000, ErrorMessage = "Maximum registrations must be between 1 and 100000.")]
    [Display(Name = "Maximum registrations")]
    public int MaxRegistrations { get; set; } = 100;

    [DataType(DataType.DateTime)]
    [Display(Name = "Registrations open")]
    public DateTime? RegistrationStart { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Registrations close")]
    public DateTime? RegistrationEnd { get; set; }

    [Display(Name = "Banner image")]
    public IFormFile? BannerFile { get; set; }

    [Display(Name = "Event logo")]
    public IFormFile? LogoFile { get; set; }

    [Display(Name = "More event photos")]
    public List<IFormFile>? GalleryFiles { get; set; }

    public List<int> RemoveImageIds { get; set; } = new();

    public string? BannerUrl { get; set; }
    public string? LogoUrl { get; set; }

    [BindNever, ValidateNever]
    public List<EventImage> ExistingImages { get; set; } = new();

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();

    [BindNever, ValidateNever]
    public Event? ExistingEvent { get; set; }

    public bool IsNew => EventId == 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime.HasValue && EndTime.HasValue && EndTime <= StartTime)
            yield return new ValidationResult("End time must be after the start time.", new[] { nameof(EndTime) });

        if (Mode == EventModes.Offline && string.IsNullOrWhiteSpace(VenueName))
            yield return new ValidationResult("Venue is required for an offline event.", new[] { nameof(VenueName) });

        if (Mode == EventModes.Online && string.IsNullOrWhiteSpace(OnlineLink))
            yield return new ValidationResult("Meeting link is required for an online event.", new[] { nameof(OnlineLink) });

        if (RegistrationStart.HasValue && RegistrationEnd.HasValue && RegistrationEnd <= RegistrationStart)
            yield return new ValidationResult("Registration close must be after registration open.", new[] { nameof(RegistrationEnd) });
    }

    public Event ToEntity() => new()
    {
        EventId = EventId,
        Title = Title,
        Description = Description,
        CategoryId = CategoryId,
        EventDate = EventDate!.Value.Date,
        StartTime = StartTime!.Value,
        EndTime = EndTime!.Value,
        Mode = Mode,
        VenueName = VenueName,
        VenueAddress = VenueAddress,
        City = City,
        OnlineLink = OnlineLink,
        OrganizerName = OrganizerName,
        ContactEmail = ContactEmail,
        ContactPhone = ContactPhone,
        PromoVideoUrl = PromoVideoUrl,
        MaxRegistrations = MaxRegistrations,
        RegistrationStart = RegistrationStart,
        RegistrationEnd = RegistrationEnd,
        BannerUrl = BannerUrl,
        LogoUrl = LogoUrl
    };

    public static EventFormViewModel FromEntity(Event e) => new()
    {
        EventId = e.EventId,
        Title = e.Title,
        Description = e.Description,
        CategoryId = e.CategoryId,
        EventDate = e.EventDate,
        StartTime = e.StartTime,
        EndTime = e.EndTime,
        Mode = e.Mode,
        VenueName = e.VenueName,
        VenueAddress = e.VenueAddress,
        City = e.City,
        OnlineLink = e.OnlineLink,
        OrganizerName = e.OrganizerName,
        ContactEmail = e.ContactEmail,
        ContactPhone = e.ContactPhone,
        PromoVideoUrl = e.PromoVideoUrl,
        MaxRegistrations = e.MaxRegistrations,
        RegistrationStart = e.RegistrationStart,
        RegistrationEnd = e.RegistrationEnd,
        BannerUrl = e.BannerUrl,
        LogoUrl = e.LogoUrl,
        ExistingEvent = e
    };
}
