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

    // For uploaded files. The caller has already found the record the file belongs to.
    public static IActionResult PrivateFile(this Controller controller, OpenedFile? opened)
    {
        if (opened is null)
        {
            return controller.NotFound();
        }

        // The type comes from the content of the file. The browser must not guess another one, or keep a copy.
        var headers = controller.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.CacheControl = "no-store";
        headers.ContentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline")
        {
            FileNameStar = opened.File.FileName
        }.ToString();
        return controller.File(opened.Content, opened.File.ContentType);
    }

    public static IActionResult Invalid(this Controller controller, string page)
    {
        controller.TempData["Error"] = string.Join(" ", controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
        return controller.LocalRedirect(page);
    }
}
