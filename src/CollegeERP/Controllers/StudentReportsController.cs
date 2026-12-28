using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

// Never [AllowAccountant]: the reports show category, caste, religion and reservation.
[Authorize(Roles = RoleNames.AnyInstitutionRole)]
[RequiresModule(Module.Students)]
[Route("/students/reports")]
public sealed class StudentReportsController(
    IStudentReportService reports, IAuditService audit, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpGet("{kind}")]
    public async Task<IActionResult> Show(StudentReport kind, StudentReportSearch search) =>
        ModelState.IsValid && Enum.IsDefined(kind) && Enum.IsDefined(search.By) && await reports.GetAsync(kind, search) is { } page ? View(page) : NotFound();

    // A POST, because every export is recorded.
    [HttpPost("{kind}/export"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Export(StudentReport kind, StudentReportSearch search, ExportFormat format)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(kind) || !Enum.IsDefined(search.By) || !Enum.IsDefined(format) ||
            await reports.ExportAsync(kind, search, format) is not { } file)
        {
            return NotFound();
        }

        return format == ExportFormat.Excel
            ? File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", kind + ".xlsx")
            : File(file, "application/pdf", kind + ".pdf");
    }

    [HttpGet("{kind}/history"), Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> History(StudentReport kind) => ModelState.IsValid && Enum.IsDefined(kind)
        ? View("History", new HistoryPage(localizer.NameOf(kind), $"/students/reports/{kind}", await audit.GetHistoryAsync<StudentReport>(kind.ToString())))
        : NotFound();
}
