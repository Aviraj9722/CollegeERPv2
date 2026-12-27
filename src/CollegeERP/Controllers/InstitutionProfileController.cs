using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[Route("/institution/profile")]
public sealed class InstitutionProfileController(
    IInstitutionService institutions, ICurrentInstitution current, IAuditService audit,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var institution = (await institutions.GetAsync(current.Id))!;
        return View(new InstitutionProfileInput
        {
            Name = institution.Name,
            Address = institution.Address,
            Phone = institution.Phone,
            Email = institution.Email,
            Website = institution.Website,
            Affiliation = institution.Affiliation
        });
    }

    [HttpGet("history")]
    public async Task<IActionResult> History()
    {
        var institution = (await institutions.GetAsync(current.Id))!;
        return View("History", new HistoryPage(
            institution.Name, "/institution/profile", await audit.GetHistoryAsync<Institution>(institution.Id.ToString())));
    }

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(InstitutionProfileInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        await institutions.UpdateAsync(current.Id, input);
        TempData["Status"] = localizer["The institution profile was saved."].Value;
        return RedirectToAction(nameof(Index));
    }
}
