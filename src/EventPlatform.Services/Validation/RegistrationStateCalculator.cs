using EventPlatform.Models.Constants;
using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;

namespace EventPlatform.Services.Validation;

public static class RegistrationStateCalculator
{
    public static RegistrationState Calculate(Event ev, IList<TicketCategory> categories, DateTime now)
    {
        var eventRemaining = Math.Max(0, ev.MaxRegistrations - ev.TotalRegistrations);

        foreach (var category in categories)
            category.Remaining = Math.Max(0, Math.Min(category.Quantity - category.Sold, eventRemaining));

        var seatsRemaining = Math.Min(eventRemaining, categories.Sum(c => Math.Max(0, c.Quantity - c.Sold)));
        var registrationEnd = ev.RegistrationEnd ?? ev.EventEndAt;

        string? closedReason =
            ev.Status == EventStatus.Cancelled ? "This event has been cancelled." :
            ev.Status != EventStatus.Published ? "Registrations open once the event is published." :
            ev.RegistrationsClosed ? "Registrations for this event are closed." :
            ev.RegistrationStart.HasValue && now < ev.RegistrationStart.Value
                ? $"Registrations open on {ev.RegistrationStart.Value:dd MMM yyyy, hh:mm tt}." :
            now > registrationEnd ? "Registrations for this event have ended." :
            seatsRemaining <= 0 ? "All seats are booked. Registrations are closed." :
            null;

        return new RegistrationState
        {
            IsOpen = closedReason is null,
            SeatsRemaining = seatsRemaining,
            Message = closedReason ?? $"{seatsRemaining} seat{(seatsRemaining == 1 ? "" : "s")} remaining"
        };
    }
}
