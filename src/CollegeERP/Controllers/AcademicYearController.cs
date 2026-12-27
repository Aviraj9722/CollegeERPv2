using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.AnyInstitutionRole)]
public sealed class AcademicYearController(IWebHostEnvironment environment) : Controller
{
    // Changes only which year this browser shows. The service accepts only a year of the person's own institution.
    [HttpPost("/academic-year"), ValidateAntiForgeryToken]
    public IActionResult Choose(Guid year, string? returnUrl)
    {
        Response.Cookies.Append(AcademicYearService.ViewedYearCookie, year.ToString(), new CookieOptions
        {
            HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Secure = !environment.IsDevelopment()
        });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
