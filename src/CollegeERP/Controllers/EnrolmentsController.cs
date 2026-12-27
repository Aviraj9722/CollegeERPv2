using System.Globalization;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.AnyInstitutionRole)]
[RequiresModule(Module.Students)]
[Route("/students")]
public sealed class EnrolmentsController(
    IEnrolmentService enrolments, IStudentService students, IAcademicYearService years, ISubjectService subjects, TimeProvider clock,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("classes")]
    public async Task<IActionResult> Classes()
    {
        var switcher = await years.GetSwitcherAsync();
        return View(new ClassesPage(switcher, switcher.Viewed is { } year ? await enrolments.GetClassesAsync(year.Id) : []));
    }

    [HttpGet("classes/{yearId:guid}/{place}")]
    public Task<IActionResult> Class(Guid yearId, string place) => ShowClassAsync(yearId, ClassPlace.Read(place), null);

    [HttpPost("classes/{yearId:guid}/{place}/roll-numbers"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRollNumbers(Guid yearId, string place, [Bind(Prefix = "rolls")] Dictionary<Guid, string?> rolls)
    {
        if (ClassPlace.Read(place) is not { } at)
        {
            return NotFound();
        }

        var numbers = new Dictionary<Guid, int?>();
        foreach (var (id, text) in rolls)
        {
            if (!string.IsNullOrWhiteSpace(text) && !int.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out _))
            {
                ModelState.AddModelError("", localizer["{0} is not a possible roll number. Use 1 to 99999.", text]);
                return await ShowClassAsync(yearId, at, rolls);
            }

            numbers[id] = string.IsNullOrWhiteSpace(text) ? null : int.Parse(text, CultureInfo.InvariantCulture);
        }

        var result = await enrolments.SetRollNumbersAsync(yearId, at, numbers);
        if (!result.Succeeded && !result.IsNotFound)
        {
            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
            return await ShowClassAsync(yearId, at, rolls);
        }

        return this.Done(localizer, result, $"/students/classes/{yearId}/{at}", localizer["The roll numbers were saved."]);
    }

    [HttpPost("classes/{yearId:guid}/{place}/assign-roll-numbers"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRollNumbers(Guid yearId, string place, RollOrder order) => ClassPlace.Read(place) is { } at
        ? this.Done(localizer, await enrolments.AssignRollNumbersAsync(yearId, at, order), $"/students/classes/{yearId}/{at}", localizer["The roll numbers were saved."])
        : NotFound();

    [HttpPost("classes/{yearId:guid}/{place}/subjects"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyGroup(Guid yearId, string place, Guid groupId)
    {
        if (ClassPlace.Read(place) is not { } at)
        {
            return NotFound();
        }

        var result = await enrolments.ApplyGroupAsync(yearId, at, groupId);
        return this.Done(localizer, result, $"/students/classes/{yearId}/{at}", localizer["Everyone in this class now has the subjects of {0}.", result.Value?.Name ?? ""]);
    }

    [HttpGet("{id:guid}/enrol")]
    public async Task<IActionResult> Enrol(Guid id, Guid? year)
    {
        if (await students.GetAsync(id) is not { Status: StudentStatus.Submitted } student)
        {
            return NotFound();
        }

        var open = (await years.GetAllAsync()).Where(y => !y.IsClosed).ToList();
        var chosen = open.FirstOrDefault(y => y.Id == year) ?? open.FirstOrDefault(y => y.Id == student.AdmissionYearId && student.EnrolmentNumber is null) ??
            open.FirstOrDefault(y => y.IsCurrent) ?? open.FirstOrDefault();
        if (chosen is null)
        {
            TempData["Error"] = localizer["There is no open academic year. An administrator can add one under Setup."].Value;
            return LocalRedirect($"/students/{id}");
        }

        // With sections, the clerk must choose one.
        var places = (await enrolments.GetClassesAsync(chosen.Id, true)).Where(c => c.Place.LevelId == student.LevelId).ToList();
        return await ShowEnrolmentAsync(student, null, chosen, new EnrolmentInput
        {
            AdmissionDate = DateOnly.FromDateTime(AuditService.ToIndia(clock.GetUtcNow().UtcDateTime)),
            Place = places.Count == 1 ? places[0].Place.ToString() : null
        });
    }

    [HttpPost("{id:guid}/enrol"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Enrol(Guid id, Guid year, [Bind(Prefix = "Input")] EnrolmentInput input)
    {
        ServiceResult<Enrolment>? result = null;
        if (ModelState.IsValid)
        {
            result = await enrolments.EnrolAsync(id, year, input);
            if (result.IsNotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                var enrolled = (await students.GetAsync(id))!;
                TempData["Status"] = localizer["{0} was enrolled with the number {1}.", enrolled.FullName, enrolled.EnrolmentNumber!].Value;
                return LocalRedirect($"/students/{id}#enrolments");
            }

            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
        }

        return await students.GetAsync(id) is { } student && await years.GetAsync(year) is { } chosen
            ? await ShowEnrolmentAsync(student, null, chosen, input, result?.Error == ValidationMessages.SectionFull)
            : NotFound();
    }

    [HttpGet("enrolments/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id) => await enrolments.GetAsync(id) is { Student.Status: StudentStatus.Submitted, Outcome: EnrolmentOutcome.Studying, AcademicYear.IsClosed: false } e
        ? await ShowEnrolmentAsync(e.Student!, e, e.AcademicYear!, new EnrolmentInput
        {
            Place = new ClassPlace(e.LevelId, e.SectionId).ToString(), AdmissionDate = e.AdmissionDate, RollNumber = e.RollNumber,
            FormNumber = e.FormNumber, UniversityNumber = e.UniversityNumber
        })
        : NotFound();

    [HttpPost("enrolments/{id:guid}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind(Prefix = "Input")] EnrolmentInput input)
    {
        ServiceResult<Enrolment>? result = null;
        if (ModelState.IsValid)
        {
            result = await enrolments.UpdateAsync(id, input);
            if (result.Succeeded || result.IsNotFound)
            {
                return this.Done(localizer, result, $"/students/enrolments/{id}", localizer["The enrolment was saved."]);
            }

            ModelState.AddModelError("", localizer[result.Error!, result.ErrorValues]);
        }

        return await enrolments.GetAsync(id) is { } enrolment
            ? await ShowEnrolmentAsync(enrolment.Student!, enrolment, enrolment.AcademicYear!, input, result?.Error == ValidationMessages.SectionFull)
            : NotFound();
    }

    // optional: the ticks under each group. Only those of the chosen group count.
    // The prefix is needed: without any tick, the binder would otherwise read the other fields of the form as groups.
    [HttpPost("enrolments/{id:guid}/subjects"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSubjects(Guid id, Guid groupId, [Bind(Prefix = "optional")] Dictionary<Guid, List<Guid>> optional) =>
        this.Done(localizer, await enrolments.SetSubjectsAsync(id, groupId, optional.GetValueOrDefault(groupId) ?? []),
            $"/students/enrolments/{id}", localizer["The subjects were saved."]);

    private async Task<IActionResult> ShowClassAsync(Guid yearId, ClassPlace? place, Dictionary<Guid, string?>? typed)
    {
        if (place is null || await years.GetAsync(yearId) is not { } year ||
            (await enrolments.GetClassesAsync(yearId, true)).FirstOrDefault(c => c.Place == place) is not { } item)
        {
            return NotFound();
        }

        var list = await enrolments.GetStudentsAsync(yearId, place);
        return View("Class", new ClassPage(year, item, list, await subjects.GetGroupsAsync(yearId, place.LevelId),
            list.ToDictionary(e => e.Id, e => typed is not null && typed.TryGetValue(e.Id, out var text) ? text : e.RollNumber?.ToString(CultureInfo.InvariantCulture))));
    }

    private async Task<IActionResult> ShowEnrolmentAsync(Student student, Enrolment? enrolment, AcademicYear year, EnrolmentInput input, bool askFull = false) =>
        View("Enrolment", new EnrolmentPage(student, enrolment, year, (await years.GetAllAsync()).Where(y => !y.IsClosed).ToList(), input,
            await enrolments.GetClassesAsync(year.Id, true),
            enrolment is null ? [] : await subjects.GetGroupsAsync(year.Id, enrolment.LevelId), askFull));
}
