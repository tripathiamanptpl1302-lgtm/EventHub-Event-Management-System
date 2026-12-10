using System.Security.Claims;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using EventPlatform.Models.Entities;
using EventPlatform.Services;
using EventPlatform.Web.Infrastructure;
using EventPlatform.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _auth;
    private readonly ITokenService _tokens;
    private readonly FileStorageService _files;

    public AccountController(IAuthService auth, ITokenService tokens, FileStorageService files)
    {
        _auth = auth;
        _tokens = tokens;
        _files = files;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var organization = new Organization
            {
                Name = model.OrganizationName,
                Email = model.Email,
                Phone = model.Phone,
                Description = model.Description
            };

            if (model.Logo is not null)
                organization.LogoUrl = await _files.SaveImageAsync(model.Logo, "logos");

            organization.OrganizationId = await _auth.RegisterOrganizationAsync(organization, model.Password);

            await SignInOrganizationAsync(organization);
            TempData["Success"] = $"Welcome, {organization.Name}! Create your first event to get started.";
            return RedirectToAction("Index", "Dashboard");
        }
        catch (BusinessException ex)
        {
            ModelState.AddBusinessErrors(ex);
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var organization = await _auth.LoginOrganizationAsync(model.Email, model.Password);
            await SignInOrganizationAsync(organization);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return RedirectToAction("Index", "Dashboard");
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task SignInOrganizationAsync(Organization organization)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, organization.OrganizationId.ToString()),
            new(ClaimTypes.Name, organization.Name),
            new(ClaimTypes.Role, Roles.Organization),
            new(AppClaimTypes.OrganizationId, organization.OrganizationId.ToString()),

            new(AppClaimTypes.ApiToken, _tokens.CreateOrganizationToken(organization.OrganizationId, organization.Name))
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
