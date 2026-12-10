using EventPlatform.Models.Constants;
using EventPlatform.Services;
using EventPlatform.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

[Authorize(Roles = Roles.Organization)]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index() =>
        View(await _dashboard.GetOrganizationDashboardAsync(User.GetOrganizationId()));
}
