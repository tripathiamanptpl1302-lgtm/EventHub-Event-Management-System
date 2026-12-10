using EventPlatform.Models.Constants;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Organization))
            return RedirectToAction("Index", "Dashboard");

        if (User.IsInRole(Roles.Admin))
            return RedirectToAction("Index", "Admin");

        return View();
    }

    public IActionResult Status(int code)
    {
        ViewData["Code"] = code;
        return View();
    }

    public IActionResult Error() => View();
}
