using EventPlatform.Models.Dtos;
using EventPlatform.Models.Entities;
using EventPlatform.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Api.Controllers;

[Route("api/events/{eventId:int}/landing")]
public class LandingPagesController : OrganizerControllerBase
{
    private readonly IBuilderService _builder;
    private readonly IEventService _events;

    public LandingPagesController(IBuilderService builder, IEventService events)
    {
        _builder = builder;
        _events = events;
    }

    [HttpGet]
    public async Task<ActionResult<LandingPage>> Get(int eventId) =>
        Ok(await _builder.GetLandingAsync(eventId, OrganizationId));

    [HttpPut]
    public async Task<IActionResult> Save(int eventId, [FromBody] LandingPage landing)
    {
        await _builder.SaveLandingAsync(eventId, OrganizationId, landing);
        return NoContent();
    }

    [HttpGet("preview")]
    public async Task<ActionResult<EventPageData>> Preview(int eventId) =>
        Ok(await _events.GetPreviewPageAsync(eventId, OrganizationId));
}
