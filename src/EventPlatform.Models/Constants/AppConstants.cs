namespace EventPlatform.Models.Constants;

public static class Roles
{
    public const string Organization = "Organization";
    public const string Admin = "Admin";
}

public static class AppClaimTypes
{
    public const string OrganizationId = "org_id";
    public const string ApiToken = "api_token";
}

public static class EventStatus
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string Cancelled = "Cancelled";
}

public static class EventModes
{
    public const string Online = "Online";
    public const string Offline = "Offline";
    public static readonly string[] All = { Offline, Online };
}

public static class EventActions
{
    public const string Publish = "Publish";
    public const string Unpublish = "Unpublish";
    public const string CloseRegistrations = "CloseRegistrations";
    public const string OpenRegistrations = "OpenRegistrations";
    public const string Cancel = "Cancel";
    public static readonly string[] All = { Publish, Unpublish, CloseRegistrations, OpenRegistrations, Cancel };
}

public static class FieldTypes
{
    public const string ShortText = "ShortText";
    public const string LongText = "LongText";
    public const string Email = "Email";
    public const string Phone = "Phone";
    public const string Number = "Number";
    public const string Dropdown = "Dropdown";
    public const string Radio = "Radio";
    public const string Checkbox = "Checkbox";
    public const string Date = "Date";
    public const string File = "File";

    public static readonly string[] All = { ShortText, LongText, Email, Phone, Number, Dropdown, Radio, Checkbox, Date, File };
    public static readonly string[] ChoiceTypes = { Dropdown, Radio, Checkbox };
    public static readonly string[] TextTypes = { ShortText, LongText, Email, Phone };
}

public static class SystemFieldKeys
{
    public const string FullName = "FullName";
    public const string Email = "Email";
    public const string Phone = "Phone";
}

public static class SectionTypes
{
    public const string About = "About";
    public const string Schedule = "Schedule";
    public const string Speakers = "Speakers";
    public const string Sponsors = "Sponsors";
    public const string Venue = "Venue";
    public const string Faqs = "FAQs";
    public const string Contact = "Contact";
    public const string Gallery = "Gallery";
    public const string Custom = "Custom";

    public static readonly string[] All = { About, Schedule, Speakers, Sponsors, Venue, Faqs, Contact, Gallery, Custom };
}

public static class LandingTemplates
{
    public const string Classic = "classic";
    public const string Modern = "modern";
    public static readonly string[] All = { Classic, Modern };
}

public static class LandingFonts
{
    public static readonly string[] All = { "Inter", "Poppins", "Roboto", "Montserrat", "Lora", "Playfair Display" };
}
