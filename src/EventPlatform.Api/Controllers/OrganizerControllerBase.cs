using System.Globalization;
using EventPlatform.Models.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventPlatform.Api.Controllers;

[ApiController]
[Authorize(Policy = ApiPolicies.Organization)]
public abstract class OrganizerControllerBase : ControllerBase
{
    protected int OrganizationId =>
        int.Parse(User.FindFirst(AppClaimTypes.OrganizationId)!.Value, CultureInfo.InvariantCulture);
}
