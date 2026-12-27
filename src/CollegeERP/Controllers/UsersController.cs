using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[Route("/institution/users")]
public sealed class UsersController(IUserService users, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await users.GetAllAsync());

    [HttpGet("create")]
    public IActionResult Create() => View(new UserCreateInput());

    [HttpPost("create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await users.CreateAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(input.LoginName), localizer[result.Error!, result.ErrorValues]);
            return View(input);
        }

        return CredentialsController.Show(this, result.Value!);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Edit(string id) =>
        await users.GetForEditAsync(id) is { } page ? View(page) : NotFound();

    [HttpPost("{id}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind(Prefix = "Input")] UserEditInput input)
    {
        if (await users.GetForEditAsync(id) is not { } page)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await users.UpdateAsync(id, input);
            if (result.Succeeded)
            {
                TempData["Status"] = localizer["{0} was saved.", result.Value!.FullName].Value;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("Input.Roles", result.IsNotFound
                ? localizer["This user was not found."]
                : localizer[result.Error!, result.ErrorValues]);
        }

        return View(page with { Input = input });
    }

    [HttpPost("{id}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(string id, bool active)
    {
        var result = await users.SetActiveAsync(id, active);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            var name = result.Value!.FullName;
            TempData["Status"] = (active ? localizer["{0} was reactivated.", name] : localizer["{0} was deactivated.", name]).Value;
        }
        else
        {
            TempData["Error"] = localizer[result.Error!, result.ErrorValues].Value;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id}/reset-password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var result = await users.ResetPasswordAsync(id);
        return result.Succeeded ? CredentialsController.Show(this, result.Value!) : NotFound();
    }
}
