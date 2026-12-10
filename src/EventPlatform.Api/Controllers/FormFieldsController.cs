using EventPlatform.Models.Entities;
using EventPlatform.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Api.Controllers;

[Route("api/events/{eventId:int}/form-fields")]
public class FormFieldsController : OrganizerControllerBase
{
    private readonly IBuilderService _builder;

    public FormFieldsController(IBuilderService builder)
    {
        _builder = builder;
    }

    [HttpGet]
    public async Task<ActionResult<List<FormField>>> Get(int eventId) =>
        Ok(await _builder.GetFormFieldsAsync(eventId, OrganizationId));

    [HttpPut]
    public async Task<ActionResult<List<FormField>>> Save(int eventId, [FromBody] List<FormField> fields)
    {
        await _builder.SaveFormFieldsAsync(eventId, OrganizationId, fields);
        return Ok(await _builder.GetFormFieldsAsync(eventId, OrganizationId));
    }
}
