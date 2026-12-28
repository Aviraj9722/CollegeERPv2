using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

// Administrators only, because resumes and identity documents are private.
[Authorize(Roles = RoleNames.Administrator)]
[Route("/institution/staff")]
public sealed class StaffController(IStaffService staff, IAuditService audit, IStringLocalizer<SharedResource> localizer) : Controller
{
    // One file of 5 MB and the rest of the form.
    private const int MaxRequest = 6 * 1024 * 1024;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await staff.GetAllAsync());

    [HttpGet("create")]
    public Task<IActionResult> Create() => FormAsync(null, new StaffInput());

    [HttpPost("create"), ValidateAntiForgeryToken]
    public Task<IActionResult> Create(StaffInput input) => SaveAsync(null, input);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id) => await staff.GetAsync(id) is { } page ? View(page) : NotFound();

    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id) => (await staff.GetAsync(id))?.Staff is { } s
        ? await FormAsync(id, new StaffInput
        {
            Name = s.Name, EmployeeNo = s.EmployeeNo, Designation = s.Designation, Phone = s.Phone, Email = s.Email, Address = s.Address, UserId = s.UserId
        })
        : NotFound();

    [HttpPost("{id:guid}/edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, StaffInput input) =>
        await staff.GetAsync(id) is null ? NotFound() : await SaveAsync(id, input);

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> History(Guid id) => (await staff.GetAsync(id))?.Staff is { } s
        ? View("History", new HistoryPage(s.Name, $"/institution/staff/{id}", await audit.GetHistoryAsync<StaffProfile>(id.ToString())))
        : NotFound();

    [HttpPost("{id:guid}/documents"), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public async Task<IActionResult> Upload(Guid id, StaffDocumentType? type, IFormFile? file) =>
        this.Done(localizer, await staff.UploadAsync(id, type, file), $"/institution/staff/{id}#documents", localizer["The document was saved."]);

    [HttpGet("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> Document(Guid id, Guid documentId) => this.PrivateFile(await staff.OpenAsync(id, documentId));

    private async Task<IActionResult> SaveAsync(Guid? id, StaffInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await staff.SaveAsync(id, input);
            if (result.Succeeded)
            {
                TempData["Status"] = localizer["{0} was saved.", result.Value!.Name].Value;
                return RedirectToAction(nameof(Details), new { result.Value.Id });
            }

            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
        }

        return await FormAsync(id, input);
    }

    private async Task<IActionResult> FormAsync(Guid? id, StaffInput input)
    {
        input.AvailableUsers = await staff.GetAvailableUsersAsync(id);
        ViewData["Id"] = id;
        return View("Form", input);
    }
}
