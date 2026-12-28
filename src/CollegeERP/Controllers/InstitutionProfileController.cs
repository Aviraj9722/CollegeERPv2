using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[Route("/institution/profile")]
public sealed class InstitutionProfileController(
    IInstitutionService institutions, ICurrentInstitution current, IFileStorage files, IAuditService audit,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    // Three pictures of 5 MB and the rest of the form.
    private const int MaxRequest = 17 * 1024 * 1024;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var institution = (await institutions.GetAsync(current.Id))!;
        return View(new OwnInstitutionInput
        {
            Name = institution.Name,
            Address = institution.Address,
            Phone = institution.Phone,
            Email = institution.Email,
            Website = institution.Website,
            Affiliation = institution.Affiliation,
            Saved = institution
        });
    }

    [HttpGet("history")]
    public async Task<IActionResult> History()
    {
        var institution = (await institutions.GetAsync(current.Id))!;
        return View("History", new HistoryPage(
            institution.Name, "/institution/profile", await audit.GetHistoryAsync<Institution>(institution.Id.ToString())));
    }

    [HttpGet("images/{image}")]
    public async Task<IActionResult> Image(string image)
    {
        var institution = (await institutions.GetAsync(current.Id))!;
        var id = image switch
        {
            nameof(OwnInstitutionInput.Logo) => institution.LogoFileId,
            nameof(OwnInstitutionInput.Stamp) => institution.StampFileId,
            nameof(OwnInstitutionInput.Signature) => institution.SignatureFileId,
            _ => null
        };
        return this.PrivateFile(id is null ? null : await files.OpenAsync(id.Value));
    }

    [HttpPost(""), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public async Task<IActionResult> Index(OwnInstitutionInput input)
    {
        if (ModelState.IsValid)
        {
            foreach (var error in await institutions.UpdateOwnAsync(input))
            {
                ModelState.AddModelError(error.Key, localizer[error.Message, error.Values]);
            }
        }

        if (!ModelState.IsValid)
        {
            input.Saved = await institutions.GetAsync(current.Id);
            return View(input);
        }

        TempData["Status"] = localizer["The institution profile was saved."].Value;
        return RedirectToAction(nameof(Index));
    }
}
