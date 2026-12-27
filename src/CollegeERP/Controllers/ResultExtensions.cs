using CollegeERP.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

public static class ResultExtensions
{
    // For small forms: shows the outcome as a message on the page the person came from.
    public static IActionResult Done<T>(
        this Controller controller, IStringLocalizer localizer, ServiceResult<T> result, string page, string success) where T : class
    {
        if (result.IsNotFound)
        {
            return controller.NotFound();
        }

        controller.TempData[result.Succeeded ? "Status" : "Error"] =
            result.Succeeded ? success : localizer[result.Error!, result.ErrorValues].Value;
        return controller.LocalRedirect(page);
    }

    public static IActionResult Invalid(this Controller controller, string page)
    {
        controller.TempData["Error"] = string.Join(" ", controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
        return controller.LocalRedirect(page);
    }
}
