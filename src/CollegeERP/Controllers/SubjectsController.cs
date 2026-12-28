using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[Route("/setup")]
public sealed class SubjectsController(
    ISubjectService subjects, IAcademicYearService years, IStructureService structure, IInstitutionSettings settings,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    private const string Subjects = "/setup/subjects";
    private const string Groups = "/setup/subject-groups";

    [HttpGet("subjects")]
    public async Task<IActionResult> Index() => View(new SubjectsPage(await subjects.GetSubjectsAsync(), new SubjectInput()));

    [HttpPost("subjects"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "New")] SubjectInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await subjects.CreateAsync(input);
            if (result.Succeeded)
            {
                return this.Done(localizer, result, Subjects, localizer["{0} was saved.", result.Value!.Name]);
            }

            ModelState.AddModelError("New.Code", localizer[result.Error!, result.ErrorValues]);
        }

        return View("Index", new SubjectsPage(await subjects.GetSubjectsAsync(), input));
    }

    [HttpPost("subjects/{id:guid}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, bool active)
    {
        var result = await subjects.SetActiveAsync(id, active);
        return this.Done(localizer, result, Subjects, localizer["{0} was saved.", result.Value?.Name ?? ""]);
    }

    [HttpPost("subjects/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await subjects.DeleteAsync(id);
        return this.Done(localizer, result, Subjects, localizer["{0} was deleted.", result.Value?.Name ?? ""]);
    }

    [HttpGet("subject-groups")]
    public async Task<IActionResult> GroupList()
    {
        var switcher = await years.GetSwitcherAsync();
        return View("Groups", new SubjectGroupsPage(switcher, switcher.Viewed is { } year ? await subjects.GetGroupsAsync(year.Id) : []));
    }

    [HttpGet("years/{yearId:guid}/subject-groups/create")]
    public Task<IActionResult> CreateGroup(Guid yearId) => ShowGroupAsync(null, yearId, new SubjectGroupInput());

    [HttpPost("years/{yearId:guid}/subject-groups/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGroup(Guid yearId, [Bind(Prefix = "Input")] SubjectGroupInput input)
    {
        if (input.LevelId is null)
        {
            ModelState.AddModelError("Input.LevelId", localizer[ValidationMessages.Required, (await settings.GetWordsAsync())[Word.Level]]);
        }

        return await SaveGroupAsync(null, yearId, input);
    }

    [HttpGet("subject-groups/{id:guid}")]
    public async Task<IActionResult> Group(Guid id) => await subjects.GetGroupAsync(id) is { } group
        ? await ShowGroupAsync(id, group.AcademicYearId, new SubjectGroupInput
        {
            LevelId = group.LevelId, Name = group.Name, ChooseMin = group.ChooseMin, ChooseMax = group.ChooseMax,
            Subjects = group.Items.ToDictionary(i => i.SubjectId, i => i.IsCompulsory ? SubjectUse.Compulsory : SubjectUse.Optional)
        })
        : NotFound();

    [HttpPost("subject-groups/{id:guid}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Group(Guid id, [Bind(Prefix = "Input")] SubjectGroupInput input) =>
        await subjects.GetGroupAsync(id) is { } group ? await SaveGroupAsync(id, group.AcademicYearId, input) : NotFound();

    [HttpPost("subject-groups/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGroup(Guid id)
    {
        var result = await subjects.DeleteGroupAsync(id);
        return this.Done(localizer, result, result.Succeeded ? Groups : $"{Groups}/{id}", localizer["{0} was deleted.", result.Value?.Name ?? ""]);
    }

    private async Task<IActionResult> SaveGroupAsync(Guid? id, Guid yearId, SubjectGroupInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await subjects.SaveGroupAsync(id, yearId, input);
            if (result.Succeeded || result.IsNotFound)
            {
                return this.Done(localizer, result, Groups, localizer["{0} was saved.", result.Value?.Name ?? ""]);
            }

            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
        }

        return await ShowGroupAsync(id, yearId, input);
    }

    private async Task<IActionResult> ShowGroupAsync(Guid? id, Guid yearId, SubjectGroupInput input)
    {
        var group = id is null ? null : await subjects.GetGroupAsync(id.Value);
        return await years.GetAsync(yearId) is { } year
            ? View("Group", new SubjectGroupPage(group, year, input,
                (await subjects.GetSubjectsAsync()).Where(s => s.IsActive || group?.Items.Any(i => i.SubjectId == s.Id) == true).ToList(),
                await structure.GetProgrammesAsync()))
            : NotFound();
    }
}
