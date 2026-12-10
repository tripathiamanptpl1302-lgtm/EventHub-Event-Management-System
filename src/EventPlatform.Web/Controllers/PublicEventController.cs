using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Services;
using EventPlatform.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventPlatform.Web.Controllers;

[AllowAnonymous]
public class PublicEventController : Controller
{
    private readonly IEventService _events;
    private readonly IRegistrationService _registrations;
    private readonly FileStorageService _files;

    public PublicEventController(IEventService events, IRegistrationService registrations, FileStorageService files)
    {
        _events = events;
        _registrations = registrations;
        _files = files;
    }

    [HttpGet("/event/{slug}")]
    public IActionResult Show(string slug) => View(model: slug);

    [HttpPost("/event/{slug}/upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [EnableRateLimiting(WebPolicies.PublicUpload)]
    public async Task<IActionResult> Upload(string slug, IFormFile? file)
    {
        if (file is null)
            return BadRequest(new { message = "Please choose a file." });

        var page = await _events.GetPublicPageAsync(slug);
        if (page is null)
            return NotFound(new { message = "Event not found." });

        if (!page.Registration.IsOpen || page.FormFields.All(f => f.FieldType != FieldTypes.File))
            return BadRequest(new { message = "This event is not accepting file uploads." });

        try
        {
            var key = await _files.SavePrivateFileAsync(file, page.Event.EventId);
            return Json(new { key, fileName = Path.GetFileName(file.FileName) });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("/event/{slug}/registered/{code}")]
    public async Task<IActionResult> Confirmation(string slug, string code)
    {
        var confirmation = await _registrations.GetConfirmationAsync(slug, code);
        return confirmation is null ? NotFound() : View(confirmation);
    }
}
