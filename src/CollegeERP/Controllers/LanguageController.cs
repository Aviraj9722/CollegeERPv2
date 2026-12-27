using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Controllers;

public sealed class LanguageController(IWebHostEnvironment environment) : Controller
{
    // The choice belongs to the browser, so it also works before sign-in.
    [HttpPost("/language"), AllowAnonymous, ValidateAntiForgeryToken]
    public IActionResult Change(string? culture, string? returnUrl)
    {
        if (SupportedLanguages.All.Any(l => l.Code == culture))
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(SupportedLanguages.FormattingCulture, culture!)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = !environment.IsDevelopment()
                });
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
