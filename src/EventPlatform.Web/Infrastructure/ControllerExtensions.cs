using System.Globalization;
using System.Security.Claims;
using EventPlatform.Models.Common;
using EventPlatform.Models.Constants;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EventPlatform.Web.Infrastructure;

public static class ControllerExtensions
{
    public static int GetOrganizationId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(AppClaimTypes.OrganizationId)
                  ?? throw new InvalidOperationException("Not logged in as an organization."),
                  CultureInfo.InvariantCulture);

    public static void AddBusinessErrors(this ModelStateDictionary modelState, BusinessException ex)
    {
        if (ex.FieldErrors.Count == 0)
        {
            modelState.AddModelError(string.Empty, ex.Message);
            return;
        }

        foreach (var (key, message) in ex.FieldErrors)
            modelState.AddModelError(key, message);
    }
}
