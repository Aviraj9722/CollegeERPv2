using System.Diagnostics;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Controllers;

public sealed class HomeController(ILogger<HomeController> logger) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index(
        [FromServices] IInstitutionService institutions, [FromServices] ICurrentInstitution current) =>
        User.IsInRole(RoleNames.PlatformAdmin)
            ? LocalRedirect("/admin/institutions")
            : View(await institutions.GetAsync(current.Id));

    [Route("/access-denied"), AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Message", "You do not have access to this page.");
    }

    [Route("/error/{status:int?}"), AllowAnonymous, IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error(int? status)
    {
        if (status == StatusCodes.Status404NotFound)
        {
            return View("Message", "This page or record was not found.");
        }

        if (status is not null)
        {
            return View("Message", "The request could not be completed. Go back, reload the page and try again.");
        }

        var reference = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
        logger.LogError(HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error, "Error reference {Reference}", reference);
        return View("Message", $"Something went wrong on our side. Reference: {reference}");
    }
}
