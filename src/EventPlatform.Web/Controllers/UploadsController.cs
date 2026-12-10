using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

[Authorize(Roles = Roles.Organization)]
public class UploadsController : Controller
{
    private readonly FileStorageService _files;

    public UploadsController(FileStorageService files)
    {
        _files = files;
    }

    [HttpPost]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Image(IFormFile? file)
    {
        if (file is null)
            return BadRequest(new { message = "Please choose an image." });

        try
        {
            var url = await _files.SaveImageAsync(file, $"org-{User.GetOrganizationId()}");
            return Json(new { url });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
