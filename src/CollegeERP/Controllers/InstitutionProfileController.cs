using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[Route("/institution/profile")]
public sealed class InstitutionProfileController(IInstitutionService institutions, ICurrentInstitution current) : Controller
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

    [HttpPost(""), ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(InstitutionProfileInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        await institutions.UpdateAsync(current.Id, input);
        TempData["Status"] = "The institution profile was saved.";
        return RedirectToAction(nameof(Index));
    }
}
