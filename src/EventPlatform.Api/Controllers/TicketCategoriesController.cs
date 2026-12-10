using EventPlatform.Models.Entities;
using EventPlatform.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Api.Controllers;

[Route("api/events/{eventId:int}/ticket-categories")]
public class TicketCategoriesController : OrganizerControllerBase
{
    private readonly IBuilderService _builder;

    public TicketCategoriesController(IBuilderService builder)
    {
        _builder = builder;
    }

    [HttpGet]
    public async Task<ActionResult<List<TicketCategory>>> Get(int eventId) =>
        Ok(await _builder.GetTicketCategoriesAsync(eventId, OrganizationId));

    [HttpPut]
    public async Task<ActionResult<List<TicketCategory>>> Save(int eventId, [FromBody] List<TicketCategory> categories)
    {
        await _builder.SaveTicketCategoriesAsync(eventId, OrganizationId, categories);
        return Ok(await _builder.GetTicketCategoriesAsync(eventId, OrganizationId));
    }
}
