using System.Security.Claims;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Services;
using EventPlatform.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly IAuthService _auth;
    private readonly IAdminService _admin;

    public AdminController(IAuthService auth, IAdminService admin)
    {
        _auth = auth;
        _admin = admin;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var admin = await _auth.LoginAdminAsync(model.Email, model.Password);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
                new(ClaimTypes.Name, admin.FullName),
                new(ClaimTypes.Role, Roles.Admin)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    public async Task<IActionResult> Index() => View(await _admin.GetOverviewAsync());

    [HttpPost]
    public async Task<IActionResult> SetOrganizationActive(int id, bool isActive)
    {
        await _admin.SetOrganizationActiveAsync(id, isActive);
        TempData["Success"] = isActive ? "Organization activated." : "Organization deactivated. Its events are hidden from the public.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetEventTakenDown(int id, bool isTakenDown)
    {
        await _admin.SetEventTakenDownAsync(id, isTakenDown);
        TempData["Success"] = isTakenDown ? "Event taken down." : "Event restored.";
        return RedirectToAction(nameof(Index));
    }
}
