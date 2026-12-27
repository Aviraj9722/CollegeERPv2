using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.PlatformAdmin)]
[Route("/admin/institutions")]
public sealed class InstitutionsController(
    IInstitutionService institutions, IModuleService modules, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await institutions.GetAllAsync());

    [HttpGet("create")]
    public IActionResult Create() => View(new InstitutionCreateInput());

    [HttpPost("create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InstitutionCreateInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await institutions.CreateAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(input.Code), localizer[result.Error!, result.ErrorValues]);
            return View(input);
        }

        return CredentialsController.Show(this, result.Value!);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id)
    {
        var institution = await institutions.GetAsync(id);
        return institution is null
            ? NotFound()
            : await EditViewAsync(institution, new InstitutionEditInput
            {
                Name = institution.Name,
                Type = institution.Type,
                Address = institution.Address,
                Phone = institution.Phone,
                Email = institution.Email,
                Website = institution.Website,
                Affiliation = institution.Affiliation
            });
    }

    [HttpPost("{id:guid}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind(Prefix = "Input")] InstitutionEditInput input)
    {
        if (!ModelState.IsValid)
        {
            var institution = await institutions.GetAsync(id);
            return institution is null ? NotFound() : await EditViewAsync(institution, input);
        }

        var result = await institutions.UpdateAsync(id, input);
        if (!result.Succeeded)
        {
            return NotFound();
        }

        TempData["Status"] = localizer["{0} was saved.", result.Value!.Name].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, bool active)
    {
        var result = await institutions.SetActiveAsync(id, active);
        if (!result.Succeeded)
        {
            return NotFound();
        }

        var name = result.Value!.Name;
        TempData["Status"] = (active ? localizer["{0} was activated.", name] : localizer["{0} was suspended.", name]).Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/modules"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetModules(Guid id, List<Module> enabled)
    {
        var result = await modules.SetEnabledAsync(id, enabled);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Status"] = localizer["The modules of {0} were saved.", result.Value!.Name].Value;
        }
        else
        {
            TempData["Error"] = localizer[result.Error!, result.ErrorValues].Value;
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/administrators/{userId}/reset-password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(Guid id, string userId)
    {
        var result = await institutions.ResetAdministratorPasswordAsync(id, userId);
        return result.Succeeded ? CredentialsController.Show(this, result.Value!) : NotFound();
    }

    private async Task<IActionResult> EditViewAsync(Institution institution, InstitutionEditInput input) =>
        View("Edit", new InstitutionEditPage(institution, input,
            await institutions.GetAdministratorsAsync(institution.Id), await modules.GetEnabledAsync(institution.Id)));
}
