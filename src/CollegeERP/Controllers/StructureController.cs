using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

// Academic years with their terms and holidays, and programmes, levels and sections.
[Authorize(Roles = RoleNames.Administrator)]
[Route("/setup")]
public sealed class StructureController(
    IAcademicYearService years, IStructureService structure, IInstitutionSettings settings, IStringLocalizer<SharedResource> localizer) : Controller
{
    private const string Years = "/setup/years";
    private const string Programmes = "/setup/programmes";
    private const string SectionsPath = "/setup/sections";

    [HttpGet("years")]
    public async Task<IActionResult> YearList() => View("Years", new YearsPage(await years.GetAllAsync(), new YearInput()));

    [HttpPost("years"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateYear([Bind(Prefix = "New")] YearInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await years.CreateAsync(input);
            if (result.Succeeded)
            {
                return this.Done(localizer, result, $"{Years}/{result.Value!.Id}", localizer["{0} was saved.", result.Value.Name]);
            }

            ModelState.AddModelError("New.StartDate", localizer[result.Error!, result.ErrorValues]);
        }

        return View("Years", new YearsPage(await years.GetAllAsync(), input));
    }

    [HttpGet("years/{id:guid}")]
    public async Task<IActionResult> Year(Guid id) => await years.GetAsync(id) is { } year
        ? View(new YearPage(year, new YearInput { Name = year.Name, StartDate = year.StartDate, EndDate = year.EndDate }, await years.GetTermsAsync(id),
            (await years.GetAllAsync()).Where(y => y.Id != id).ToList()))
        : NotFound();

    [HttpPost("years/{id:guid}/copy"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyYear(Guid id, Guid from)
    {
        var result = await years.CopyFromAsync(id, from);
        var words = await settings.GetWordsAsync();
        return this.Done(localizer, result, $"{Years}/{id}", result.Value is { } copy
            ? localizer["Copied from {0}. {1}: {2}. Subject groups: {3}.", copy.From.Name, words[Word.Section], copy.Sections, copy.SubjectGroups] : "");
    }

    [HttpGet("years/{id:guid}/calendar")]
    public async Task<IActionResult> Calendar(Guid id) => await years.GetAsync(id) is { } year
        ? View(new CalendarPage(year, await years.GetCalendarAsync(id), new CalendarDayInput()))
        : NotFound();

    [HttpPost("years/{id:guid}/calendar"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCalendarDays(Guid id, [Bind(Prefix = "New")] CalendarDayInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await years.AddCalendarDaysAsync(id, input);
            // A closed year has no form to show the message in.
            if (result.Succeeded || result.IsNotFound || result.Error == ValidationMessages.YearClosed)
            {
                return this.Done(localizer, result, $"{Years}/{id}/calendar", localizer["{0} was saved.", input.Description]);
            }

            ModelState.AddModelError("New.Date", localizer[result.Error!, result.ErrorValues]);
        }

        return await years.GetAsync(id) is { } year ? View("Calendar", new CalendarPage(year, await years.GetCalendarAsync(id), input)) : NotFound();
    }

    [HttpPost("years/{id:guid}/working-days"), ValidateAntiForgeryToken]
    public Task<IActionResult> SetWorkingDays(Guid id, List<DayOfWeek> days) =>
        SaveAsync($"{Years}/{id}/calendar", () => years.SetWorkingDaysAsync(id, days), _ => localizer["The working days were saved."]);

    [HttpPost("years/{id:guid}/calendar/{dayId:guid}/delete"), ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteCalendarDay(Guid id, Guid dayId) =>
        SaveAsync($"{Years}/{id}/calendar", () => years.DeleteCalendarDayAsync(id, dayId), _ => localizer["The date was deleted."]);

    [HttpPost("years/{id:guid}"), ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateYear(Guid id, [Bind(Prefix = "Input")] YearInput input) =>
        SaveYearAsync(id, () => years.UpdateAsync(id, input));

    [HttpPost("years/{id:guid}/terms"), ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateTerms(Guid id, List<TermInput> terms) => SaveYearAsync(id, () => years.UpdateTermsAsync(id, terms));

    [HttpPost("years/{id:guid}/current"), ValidateAntiForgeryToken]
    public Task<IActionResult> MakeCurrent(Guid id) => SaveYearAsync(id, () => years.MakeCurrentAsync(id));

    [HttpPost("years/{id:guid}/close"), ValidateAntiForgeryToken]
    public Task<IActionResult> Close(Guid id) => SaveYearAsync(id, () => years.CloseAsync(id));

    [HttpPost("years/{id:guid}/reopen"), ValidateAntiForgeryToken]
    public Task<IActionResult> Reopen(Guid id, ReopenInput input) => SaveYearAsync(id, () => years.ReopenAsync(id, input.Reason));

    [HttpGet("programmes")]
    public async Task<IActionResult> ProgrammeList() => View("Programmes", new StructurePage(
        await structure.GetPatternsAsync(), await structure.GetProgrammesAsync(), new TermPatternInput(), new ProgrammeInput()));

    [HttpPost("term-patterns"), ValidateAntiForgeryToken]
    public Task<IActionResult> CreatePattern([Bind(Prefix = "NewPattern")] TermPatternInput input) =>
        SaveAsync(Programmes, () => structure.CreatePatternAsync(input), p => localizer["{0} was saved.", p.Name]);

    [HttpPost("term-patterns/{id:guid}/delete"), ValidateAntiForgeryToken]
    public Task<IActionResult> DeletePattern(Guid id) =>
        SaveAsync(Programmes, () => structure.DeletePatternAsync(id), p => localizer["{0} was deleted.", p.Name]);

    [HttpPost("programmes"), ValidateAntiForgeryToken]
    public Task<IActionResult> CreateProgramme([Bind(Prefix = "NewProgramme")] ProgrammeInput input) =>
        SaveAsync(Programmes, () => structure.CreateProgrammeAsync(input), p => localizer["{0} was saved.", p.Name]);

    [HttpGet("programmes/{id:guid}")]
    public async Task<IActionResult> Programme(Guid id) => await structure.GetProgrammeAsync(id) is { } programme
        ? View(new ProgrammePage(programme,
            new ProgrammeInput { Name = programme.Name, Code = programme.Code, TermPatternId = programme.TermPatternId },
            await structure.GetPatternsAsync(),
            new LevelInput { Order = programme.Levels.Select(l => l.Order).DefaultIfEmpty().Max() + 1 }))
        : NotFound();

    [HttpPost("programmes/{id:guid}"), ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateProgramme(Guid id, [Bind(Prefix = "Input")] ProgrammeInput input) =>
        SaveAsync($"{Programmes}/{id}", () => structure.UpdateProgrammeAsync(id, input), p => localizer["{0} was saved.", p.Name]);

    [HttpPost("programmes/{id:guid}/status"), ValidateAntiForgeryToken]
    public Task<IActionResult> SetProgrammeStatus(Guid id, bool active) =>
        SaveAsync($"{Programmes}/{id}", () => structure.SetProgrammeActiveAsync(id, active), p => localizer["{0} was saved.", p.Name]);

    [HttpPost("programmes/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProgramme(Guid id)
    {
        var result = await structure.DeleteProgrammeAsync(id);
        return this.Done(localizer, result, result.Succeeded ? Programmes : $"{Programmes}/{id}", localizer["{0} was deleted.", result.Value?.Name ?? ""]);
    }

    [HttpPost("programmes/{id:guid}/levels"), ValidateAntiForgeryToken]
    public Task<IActionResult> CreateLevel(Guid id, [Bind(Prefix = "NewLevel")] LevelInput input) =>
        SaveAsync($"{Programmes}/{id}", () => structure.CreateLevelAsync(id, input), l => localizer["{0} was saved.", l.Name]);

    [HttpGet("levels/{id:guid}")]
    public async Task<IActionResult> Level(Guid id) => await structure.GetLevelAsync(id) is { } level
        ? View(new LevelPage(level, new LevelInput { Name = level.Name, Code = level.Code, Order = level.Order, IsFinal = level.IsFinal }))
        : NotFound();

    [HttpPost("levels/{id:guid}"), ValidateAntiForgeryToken]
    public Task<IActionResult> UpdateLevel(Guid id, [Bind(Prefix = "Input")] LevelInput input) =>
        SaveAsync($"/setup/levels/{id}", () => structure.UpdateLevelAsync(id, input), l => localizer["{0} was saved.", l.Name]);

    [HttpPost("levels/{id:guid}/status"), ValidateAntiForgeryToken]
    public Task<IActionResult> SetLevelStatus(Guid id, bool active) =>
        SaveAsync($"/setup/levels/{id}", () => structure.SetLevelActiveAsync(id, active), l => localizer["{0} was saved.", l.Name]);

    [HttpPost("levels/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLevel(Guid id)
    {
        var result = await structure.DeleteLevelAsync(id);
        return this.Done(localizer, result, result.Succeeded ? $"{Programmes}/{result.Value!.ProgrammeId}" : $"/setup/levels/{id}",
            localizer["{0} was deleted.", result.Value?.Name ?? ""]);
    }

    [HttpGet("sections")]
    public async Task<IActionResult> Sections()
    {
        var year = (await years.GetSwitcherAsync()).Viewed;
        return View(new SectionsPage(year, year is null ? [] : await structure.GetSectionsAsync(year.Id),
            await structure.GetProgrammesAsync(), new SectionInput()));
    }

    [HttpPost("years/{id:guid}/sections"), ValidateAntiForgeryToken]
    public Task<IActionResult> CreateSection(Guid id, [Bind(Prefix = "New")] SectionInput input) =>
        SaveAsync(SectionsPath, () => structure.CreateSectionAsync(id, input), s => localizer["{0} was saved.", s.Name]);

    [HttpPost("sections/{id:guid}/delete"), ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteSection(Guid id) =>
        SaveAsync(SectionsPath, () => structure.DeleteSectionAsync(id), s => localizer["{0} was deleted.", s.Name]);

    private Task<IActionResult> SaveYearAsync(Guid id, Func<Task<ServiceResult<AcademicYear>>> save) =>
        SaveAsync($"{Years}/{id}", save, y => localizer["{0} was saved.", y.Name]);

    private async Task<IActionResult> SaveAsync<T>(string page, Func<Task<ServiceResult<T>>> save, Func<T, string> success) where T : class
    {
        if (!ModelState.IsValid)
        {
            return this.Invalid(page);
        }

        var result = await save();
        return this.Done(localizer, result, page, result.Succeeded ? success(result.Value!) : "");
    }
}
