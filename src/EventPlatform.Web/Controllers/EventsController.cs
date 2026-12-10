using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Dtos;
using EventPlatform.Services;
using EventPlatform.Services.Validation;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventPlatform.Web.Controllers;

[Authorize(Roles = Roles.Organization)]
public class EventsController : Controller
{
    private readonly IEventService _events;
    private readonly IRegistrationService _registrations;
    private readonly FileStorageService _files;

    public EventsController(IEventService events, IRegistrationService registrations, FileStorageService files)
    {
        _events = events;
        _registrations = registrations;
        _files = files;
    }

    private int OrganizationId => User.GetOrganizationId();

    public async Task<IActionResult> Index() =>
        View(await _events.GetMyEventsAsync(OrganizationId));

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new EventFormViewModel
        {
            OrganizerName = User.Identity?.Name ?? string.Empty,
            EventDate = DateTime.Today.AddDays(14),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(17, 0, 0)
        };
        return await EventFormView(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        model.EventId = 0;
        if (!ModelState.IsValid)
            return await EventFormView(model);

        try
        {
            var ev = model.ToEntity();
            ev.BannerUrl = await SaveImageAsync(model.BannerFile, ev.BannerUrl);
            ev.LogoUrl = await SaveImageAsync(model.LogoFile, ev.LogoUrl);

            var eventId = await _events.CreateAsync(OrganizationId, ev);

            var photoError = await SaveGalleryAsync(eventId, model);
            if (photoError is null)
                TempData["Success"] = "Event created. Next, design its landing page.";
            else
                TempData["Error"] = "Event created, but some photos were not saved: " + photoError;

            return RedirectToAction(nameof(Landing), new { id = eventId });
        }
        catch (BusinessException ex)
        {
            ModelState.AddBusinessErrors(ex);
            return await EventFormView(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ev = await _events.GetOwnedAsync(id, OrganizationId);
        return await EventFormView(EventFormViewModel.FromEntity(ev));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EventFormViewModel model)
    {
        var existing = await _events.GetOwnedAsync(id, OrganizationId);
        model.EventId = id;
        model.ExistingEvent = existing;

        if (!ModelState.IsValid)
            return await EventFormView(model);

        try
        {
            var ev = model.ToEntity();

            ev.BannerUrl = await SaveImageAsync(model.BannerFile, existing.BannerUrl);
            ev.LogoUrl = await SaveImageAsync(model.LogoFile, existing.LogoUrl);

            await _events.UpdateAsync(OrganizationId, ev);

            var photoError = await SaveGalleryAsync(id, model);
            if (photoError is not null)
            {
                TempData["Error"] = "Details saved, but some photos were not saved: " + photoError;
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["Success"] = "Event details saved.";
            return RedirectToAction(nameof(Landing), new { id });
        }
        catch (BusinessException ex)
        {
            ModelState.AddBusinessErrors(ex);
            return await EventFormView(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Landing(int id) => View(await _events.GetOwnedAsync(id, OrganizationId));

    [HttpGet]
    public async Task<IActionResult> Form(int id) => View(await _events.GetOwnedAsync(id, OrganizationId));

    [HttpGet]
    public async Task<IActionResult> Tickets(int id) => View(await _events.GetOwnedAsync(id, OrganizationId));

    [HttpGet]
    public async Task<IActionResult> Preview(int id) => View(await _events.GetOwnedAsync(id, OrganizationId));

    [HttpGet]
    public async Task<IActionResult> Publish(int id)
    {
        var page = await _events.GetPreviewPageAsync(id, OrganizationId);
        return View(new PublishViewModel
        {
            Event = page.Event,
            Page = page,
            PublicUrl = PublicUrl(page.Event.Slug)
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateSlug(int id, string slug)
    {
        try
        {
            await _events.UpdateSlugAsync(id, OrganizationId, slug);
            TempData["Success"] = "Public link updated.";
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Publish), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, string statusAction, string? returnTo)
    {
        try
        {
            await _events.ChangeStatusAsync(id, OrganizationId, statusAction);
            TempData["Success"] = statusAction switch
            {
                EventActions.Publish => "Your event is live! Share the public link.",
                EventActions.Unpublish => "Event unpublished. The public page is hidden now.",
                EventActions.CloseRegistrations => "Registrations closed.",
                EventActions.OpenRegistrations => "Registrations reopened.",
                EventActions.Cancel => "Event cancelled. Visitors will see a cancelled notice.",
                _ => "Saved."
            };
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return returnTo == "publish"
            ? RedirectToAction(nameof(Publish), new { id })
            : RedirectToAction(nameof(Manage), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await _events.DeleteAsync(id, OrganizationId);
        TempData["Success"] = "Event deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Manage(int id, RegistrationFilter filter)
    {
        var ev = await _events.GetOwnedAsync(id, OrganizationId);

        return View(new ManageEventViewModel
        {
            Event = ev,
            Stats = await _events.GetStatsAsync(id, OrganizationId),
            Participants = await _registrations.SearchAsync(id, OrganizationId, filter),
            Filter = filter,
            PublicUrl = PublicUrl(ev.Slug)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Participant(int id, int registrationId)
    {
        var registration = await _registrations.GetDetailsAsync(registrationId, OrganizationId);
        if (registration.EventId != id)
            return NotFound();

        return PartialView("_ParticipantDetails", registration);
    }

    [HttpGet]
    public async Task<IActionResult> ParticipantFile(int id, int registrationId, int fieldId)
    {
        var registration = await _registrations.GetDetailsAsync(registrationId, OrganizationId);
        if (registration.EventId != id)
            return NotFound();

        var key = registration.Answers.FirstOrDefault(a => a.FormFieldId == fieldId)?.AnswerValue;
        if (!FormAnswerValidator.IsValidFileKey(key, id))
            return NotFound();

        var path = _files.GetPrivateFilePath(key!);
        if (path is null)
            return NotFound();

        var extension = Path.GetExtension(path).ToLowerInvariant();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/octet-stream"
        };

        return PhysicalFile(path, contentType, $"{registration.RegistrationCode}-field{fieldId}{extension}");
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(int id, RegistrationFilter filter)
    {
        var ev = await _events.GetOwnedAsync(id, OrganizationId);
        var bytes = await _registrations.ExportCsvAsync(id, OrganizationId, filter);
        return File(bytes, "text/csv", $"{ev.Slug}-participants-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }

    private async Task<IActionResult> EventFormView(EventFormViewModel model)
    {
        var categories = await _events.GetCategoriesAsync();
        model.Categories = categories.Select(c => new SelectListItem(c.Name, c.CategoryId.ToString()));

        if (!model.IsNew)
            model.ExistingImages = await _events.GetImagesAsync(model.EventId, OrganizationId);

        return View("EventForm", model);
    }

    private async Task<string?> SaveGalleryAsync(int eventId, EventFormViewModel model)
    {
        try
        {
            foreach (var imageId in model.RemoveImageIds)
                await _events.DeleteImageAsync(imageId, eventId, OrganizationId);

            foreach (var file in model.GalleryFiles ?? new List<IFormFile>())
            {
                var url = await _files.SaveImageAsync(file, $"org-{OrganizationId}");
                await _events.AddImageAsync(eventId, OrganizationId, url);
            }

            return null;
        }
        catch (BusinessException ex)
        {
            return ex.Message;
        }
    }

    private async Task<string?> SaveImageAsync(IFormFile? file, string? currentUrl) =>
        file is null ? currentUrl : await _files.SaveImageAsync(file, $"org-{OrganizationId}");

    private string PublicUrl(string slug) => $"{Request.Scheme}://{Request.Host}/event/{slug}";
}
