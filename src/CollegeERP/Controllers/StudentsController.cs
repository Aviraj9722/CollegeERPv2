using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

[Authorize(Roles = RoleNames.AnyInstitutionRole)]
[RequiresModule(Module.Students)]
[Route("/students")]
public sealed class StudentsController(
    IStudentService students, IStudentDocumentService documents, IInstitutionSettings settings, IIdentityNumberProtector numbers,
    IModuleService modules, IEnrolmentService enrolments, IFileStorage files, IAuditService audit, IStringLocalizer<SharedResource> localizer) : Controller
{
    // Two pictures of 5 MB and the rest of the form.
    private const int MaxRequest = 12 * 1024 * 1024;

    [HttpGet(""), AllowAccountant]
    public async Task<IActionResult> Index(StudentSearch search) =>
        View(await students.SearchAsync(search, (await modules.GetOpenAsync()).Contains(Module.Students)));

    [HttpGet("create")]
    public async Task<IActionResult> Create(Guid? copyFrom) =>
        await students.GetFormAsync(null, copyFrom) is { } page ? View("Form", page) : NotFound();

    [HttpPost("create"), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public Task<IActionResult> Create([Bind(Prefix = "Input")] StudentInput input, bool send) => SaveAsync(null, input, send);

    // check: also marks what is missing for the submission.
    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id, bool check)
    {
        if (await students.GetFormAsync(id) is not { Student.Status: not StudentStatus.Cancelled } page)
        {
            return NotFound();
        }

        if (check)
        {
            await AddErrorsAsync(await students.GetMissingAsync(id));
        }

        return View("Form", page);
    }

    [HttpPost("{id:guid}/edit"), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public Task<IActionResult> Edit(Guid id, [Bind(Prefix = "Input")] StudentInput input, bool send) => SaveAsync(id, input, send);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id) => await students.GetAsync(id) is { } student
        ? View(new StudentPage(student, numbers.Mask(student), await settings.GetAdmissionFormAsync(), await documents.GetAllAsync(id),
            await documents.GetChecklistAsync(student), (await settings.GetChoicesAsync())[LookupList.DocumentType].ToList(), await enrolments.GetHistoryAsync(id)))
        : NotFound();

    [HttpPost("{id:guid}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, CancelAdmissionInput input)
    {
        if (!ModelState.IsValid)
        {
            return this.Invalid($"/students/{id}");
        }

        var result = await students.CancelAsync(id, input.Reason);
        return this.Done(localizer, result, $"/students/{id}", localizer["The admission of {0} was cancelled.", result.Value?.FullName ?? ""]);
    }

    // A POST, so that every look is on purpose and is recorded.
    [HttpPost("{id:guid}/identity-number"), ValidateAntiForgeryToken, Authorize(Roles = RoleNames.Administrator)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> IdentityNumber(Guid id)
    {
        var result = await students.RevealIdentityNumberAsync(id);
        return result.Succeeded ? View(result.Value) : NotFound();
    }

    [HttpGet("{id:guid}/history"), Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> History(Guid id) => await students.GetAsync(id) is { } student
        ? View("History", new HistoryPage(student.FullName, $"/students/{id}", await audit.GetHistoryAsync<Student>(id.ToString())))
        : NotFound();

    [HttpGet("{id:guid}/photo")]
    public async Task<IActionResult> Photo(Guid id) => await SendAsync((await students.GetAsync(id))?.PhotoFileId);

    [HttpGet("{id:guid}/signature")]
    public async Task<IActionResult> Signature(Guid id) => await SendAsync((await students.GetAsync(id))?.SignatureFileId);

    [HttpPost("{id:guid}/documents"), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public async Task<IActionResult> Upload(Guid id, string? documentType, IFormFile? file) =>
        this.Done(localizer, await documents.UploadAsync(id, documentType, file), $"/students/{id}#documents", localizer["The document was saved."]);

    [HttpPost("{id:guid}/documents/{documentId:guid}/replace"), ValidateAntiForgeryToken, RequestSizeLimit(MaxRequest)]
    public async Task<IActionResult> Replace(Guid id, Guid documentId, IFormFile? file) =>
        this.Done(localizer, await documents.ReplaceAsync(id, documentId, file), $"/students/{id}#documents", localizer["The document was replaced."]);

    [HttpPost("{id:guid}/documents/{documentId:guid}/verify"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(Guid id, Guid documentId) =>
        this.Done(localizer, await documents.VerifyAsync(id, documentId), $"/students/{id}#documents", localizer["The document was marked as verified."]);

    [HttpGet("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> Document(Guid id, Guid documentId) => Send(await documents.OpenAsync(id, documentId));

    private async Task<IActionResult> SaveAsync(Guid? id, StudentInput input, bool send)
    {
        IReadOnlyList<StudentListItem> matches = [];
        if (ModelState.IsValid)
        {
            var result = await students.SaveAsync(id, input, send);
            if (result.IsNotFound)
            {
                return NotFound();
            }

            if (result.Student is { } student)
            {
                if (result.Errors.Count > 0)
                {
                    TempData["Error"] = localizer["The admission is not complete, so it was kept as a draft. Fill in the marked fields and submit it again."].Value;
                    return LocalRedirect($"/students/{student.Id}/edit?check=true");
                }

                TempData["Status"] = (student.Status == StudentStatus.Draft
                    ? localizer["The draft of {0} was saved.", student.FullName]
                    : localizer["The admission of {0} was saved.", student.FullName]).Value;
                return LocalRedirect($"/students/{student.Id}");
            }

            await AddErrorsAsync(result.Errors);
            matches = result.Matches;
        }

        return await students.GetFormAsync(id, input, matches) is { } page ? View("Form", page) : NotFound();
    }

    private async Task AddErrorsAsync(IEnumerable<FieldError> errors)
    {
        var words = await settings.GetWordsAsync();
        foreach (var error in errors)
        {
            var field = Enum.TryParse<Word>(error.Field, out var word) ? words[word] : localizer[error.Field].Value;
            ModelState.AddModelError($"Input.{error.Key}", localizer[error.Message, error.Values.Length > 0 ? error.Values : [field]]);
        }
    }

    private async Task<IActionResult> SendAsync(Guid? fileId) => Send(fileId is null ? null : await files.OpenAsync(fileId.Value));

    private IActionResult Send(OpenedFile? opened)
    {
        if (opened is null)
        {
            return NotFound();
        }

        // The type comes from the content of the file. The browser must not guess another one, or keep a copy.
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "no-store";
        Response.Headers.ContentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline")
        {
            FileNameStar = opened.File.FileName
        }.ToString();
        return File(opened.Content, opened.File.ContentType);
    }
}
