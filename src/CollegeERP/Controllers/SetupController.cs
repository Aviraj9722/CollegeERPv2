using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

// The starting setup, words, lists, the admission form and the required documents.
[Authorize(Roles = RoleNames.Administrator)]
[Route("/setup")]
public sealed class SetupController(
    IInstitutionSettings settings, IStructureService structure, INumberSeriesService numbers, IStartingSetupService start,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await start.GetPageAsync());

    [HttpPost("start"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UseStartingSetup(string setup)
    {
        var result = await start.ApplyAsync(setup);
        return this.Done(localizer, result, "/setup", result.Value is { } used
            ? localizer["The starting setup was added: {0}. Check it and change what is different at your institution.", localizer[used.Name]] : "");
    }

    [HttpGet("words")]
    public async Task<IActionResult> Words() => View(await settings.GetOwnWordsAsync());

    [HttpPost("words"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Words(Dictionary<Word, string?> words)
    {
        if (words.Values.Any(w => w?.Trim().Length > 50))
        {
            ModelState.AddModelError("", localizer["A word can have at most {0} characters.", 50]);
        }

        if (!ModelState.IsValid)
        {
            return this.Invalid("/setup/words");
        }

        await settings.SetWordsAsync(words);
        TempData["Status"] = localizer["The words were saved."].Value;
        return LocalRedirect("/setup/words");
    }

    [HttpPost("words/usual"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UseUsualWords(string setup)
    {
        if (StartingSetup.All.FirstOrDefault(s => s.Key == setup) is not { Words.Count: > 0 } start)
        {
            return NotFound();
        }

        await settings.SetWordsAsync(start.In(localizer));
        TempData["Status"] = localizer["The words were saved."].Value;
        return LocalRedirect("/setup/words");
    }

    [HttpGet("lists/{list}")]
    public async Task<IActionResult> List(LookupList list) => ModelState.IsValid && Enum.IsDefined(list)
        ? View(new LookupPage(list, await settings.GetValuesAsync(list), new LookupInput()))
        : NotFound();

    [HttpPost("lists/{list}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddValues(LookupList list, [Bind(Prefix = "New")] LookupInput input)
    {
        if (!Enum.IsDefined(list))
        {
            return NotFound();
        }

        return ModelState.IsValid
            ? this.Done(localizer, await settings.AddValuesAsync(list, input.Values), $"/setup/lists/{list}", localizer["The list was saved."])
            : this.Invalid($"/setup/lists/{list}");
    }

    [HttpPost("list-values/{id:guid}/status"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetValueStatus(Guid id, bool active) => ListDone(await settings.SetValueActiveAsync(id, active));

    [HttpPost("list-values/{id:guid}/move"), ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveValue(Guid id, bool up) => ListDone(await settings.MoveValueAsync(id, up));

    [HttpGet("admission-form")]
    public async Task<IActionResult> AdmissionForm() =>
        View(new AdmissionFormPage(await settings.GetAdmissionFormAsync(activeOnly: false), new CustomFieldInput()));

    [HttpPost("admission-form"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRules(Dictionary<AdmissionField, FieldRule> rules)
    {
        if (!ModelState.IsValid || !rules.Keys.All(Enum.IsDefined) || !rules.Values.All(Enum.IsDefined))
        {
            return this.Invalid("/setup/admission-form");
        }

        await settings.SetRulesAsync(rules);
        TempData["Status"] = localizer["The admission form was saved."].Value;
        return LocalRedirect("/setup/admission-form");
    }

    [HttpPost("extra-fields"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddField([Bind(Prefix = "New")] CustomFieldInput input) => ModelState.IsValid
        ? this.Done(localizer, await settings.AddFieldAsync(input), "/setup/admission-form", localizer["{0} was saved.", input.Label])
        : this.Invalid("/setup/admission-form");

    [HttpPost("extra-fields/{id:guid}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetField(Guid id, bool active, bool required) =>
        this.Done(localizer, await settings.SetFieldAsync(id, active, required), "/setup/admission-form", localizer["The admission form was saved."]);

    [HttpGet("required-documents")]
    public async Task<IActionResult> RequiredDocuments()
    {
        var choices = await settings.GetChoicesAsync();
        return View(new RequiredDocumentsPage(await settings.GetRequiredDocumentsAsync(), await structure.GetProgrammesAsync(),
            choices[LookupList.DocumentType].ToList(), choices[LookupList.Category].ToList(), new RequiredDocumentInput()));
    }

    [HttpPost("required-documents"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRequiredDocument([Bind(Prefix = "New")] RequiredDocumentInput input) => ModelState.IsValid
        ? this.Done(localizer, await settings.AddRequiredDocumentAsync(input), "/setup/required-documents", localizer["{0} was saved.", input.DocumentType])
        : this.Invalid("/setup/required-documents");

    [HttpPost("required-documents/{id:guid}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRequiredDocument(Guid id)
    {
        var result = await settings.DeleteRequiredDocumentAsync(id);
        return this.Done(localizer, result, "/setup/required-documents", localizer["{0} was deleted.", result.Value?.DocumentType ?? ""]);
    }

    [HttpGet("number-formats")]
    public async Task<IActionResult> NumberFormats()
    {
        var series = await numbers.GetAsync(NumberPurpose.EnrolmentNumber);
        return await ShowNumberFormatAsync(new NumberFormatInput
        {
            Pattern = series.Pattern, Digits = series.Digits, StartNumber = series.StartNumber, ResetRule = series.ResetRule
        });
    }

    // save: false only shows a sample.
    [HttpPost("number-formats"), ValidateAntiForgeryToken]
    public async Task<IActionResult> NumberFormats([Bind(Prefix = "Input")] NumberFormatInput input, bool save)
    {
        if (!ModelState.IsValid || !save)
        {
            return await ShowNumberFormatAsync(input);
        }

        var result = await numbers.SetAsync(NumberPurpose.EnrolmentNumber, input);
        return result.Succeeded
            ? this.Done(localizer, result, "/setup/number-formats", localizer["The number format was saved."])
            : await ShowNumberFormatAsync(input);
    }

    private async Task<IActionResult> ShowNumberFormatAsync(NumberFormatInput input)
    {
        if (!ModelState.IsValid)
        {
            return View("NumberFormat", new NumberFormatPage(input, null));
        }

        var sample = await numbers.GetSampleAsync(NumberPurpose.EnrolmentNumber, input);
        if (!sample.Succeeded)
        {
            ModelState.AddModelError("Input.Pattern", localizer[sample.Error!, sample.ErrorValues]);
        }

        return View("NumberFormat", new NumberFormatPage(input, sample.Value));
    }

    private IActionResult ListDone(ServiceResult<LookupValue> result) =>
        this.Done(localizer, result, $"/setup/lists/{result.Value?.List}", localizer["The list was saved."]);
}
