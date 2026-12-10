using EventPlatform.Models.Dtos;
using EventPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventPlatform.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/events")]
public class PublicEventsController : ControllerBase
{
    private readonly IEventService _events;
    private readonly IRegistrationService _registrations;

    public PublicEventsController(IEventService events, IRegistrationService registrations)
    {
        _events = events;
        _registrations = registrations;
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<EventPageData>> Get(string slug)
    {
        var page = await _events.GetPublicPageAsync(slug);
        return page is null ? NotFound(new { message = "Event not found." }) : Ok(page);
    }

    [HttpPost("{slug}/registrations")]
    [EnableRateLimiting(ApiPolicies.PublicRegistration)]
    public async Task<ActionResult<RegistrationResult>> Register(string slug, [FromBody] RegistrationRequest request)
    {
        var confirmation = await _registrations.RegisterAsync(slug, request);
        return Ok(new RegistrationResult { RegistrationCode = confirmation.RegistrationCode });
    }
}
