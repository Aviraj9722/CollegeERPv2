using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.AnyInstitutionRole)]
[RequiresModule(Module.Students)]
[Route("/students")]
public sealed class PromotionsController(
    IPromotionService promotions, IAcademicYearService years, IStringLocalizer<SharedResource> localizer) : Controller
{
    private const string List = "/students/promotions";

    [HttpGet("promotions")]
    public async Task<IActionResult> Index()
    {
        var switcher = await years.GetSwitcherAsync();
        return View(new PromotionsPage(switcher,
            switcher.Viewed is { } year ? await promotions.GetLevelsAsync(year.Id) : [],
            switcher.Viewed is { } viewed ? await promotions.GetBatchesAsync(viewed.Id) : []));
    }

    [HttpGet("promotions/create")]
    public async Task<IActionResult> Create(Guid from, Guid level, Guid? section, Guid? to) =>
        await promotions.GetPlanAsync(from, level, section, to) is { From.IsClosed: false } plan ? View(new PromotionPage(plan, Suggest(plan), false)) : NotFound();

    [HttpPost("promotions/create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Guid from, Guid level, Guid? section, [Bind(Prefix = "Input")] PromotionInput input)
    {
        ServiceResult<PromotionBatch>? result = null;
        if (ModelState.IsValid)
        {
            result = await promotions.PromoteAsync(from, level, section, input);
            if (result.IsNotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                return this.Done(localizer, result, List, localizer["The outcome of {0} students was saved.", input.Outcomes.Values.Count(o => !string.IsNullOrEmpty(o))]);
            }

            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
        }

        return await promotions.GetPlanAsync(from, level, section, input.ToYearId) is { } plan
            ? View(new PromotionPage(plan, input, result?.Error == ValidationMessages.SectionWouldBeFull))
            : NotFound();
    }

    [HttpPost("promotions/{id:guid}/undo"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Undo(Guid id) =>
        this.Done(localizer, await promotions.UndoAsync(id), List, localizer["The promotion was undone."]);

    [HttpPost("{id:guid}/leave"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(Guid id, LeavingInput input)
    {
        if (!ModelState.IsValid)
        {
            return this.Invalid($"/students/{id}");
        }

        var result = await promotions.LeaveAsync(id, input);
        return this.Done(localizer, result, $"/students/{id}", localizer["{0} was saved.", result.Value?.FullName ?? ""]);
    }

    [HttpPost("{id:guid}/undo-leaving"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UndoLeaving(Guid id)
    {
        var result = await promotions.UndoLeavingAsync(id);
        return this.Done(localizer, result, $"/students/{id}", localizer["{0} was saved.", result.Value?.FullName ?? ""]);
    }

    // Everyone moves up, into the section with the same name. In a final level everyone completes.
    private static PromotionInput Suggest(PromotionPlan plan)
    {
        var usual = plan.Choices.Contains(EnrolmentOutcome.Promoted) ? nameof(EnrolmentOutcome.Promoted)
            : plan.Level.IsFinal ? nameof(EnrolmentOutcome.Completed) : null;
        return new PromotionInput
        {
            ToYearId = plan.To?.Id, LeavingDate = plan.From.EndDate,
            Outcomes = plan.Students.Where(s => !s.IsEnrolled).ToDictionary(s => s.Enrolment.Id, _ => usual),
            Sections = plan.OldSections.ToDictionary(s => s?.Id.ToString() ?? PromotionInput.NoSection,
                s => plan.NewSections.FirstOrDefault(n => string.Equals(n.Name, s?.Name, StringComparison.OrdinalIgnoreCase))?.Id)
        };
    }
}
