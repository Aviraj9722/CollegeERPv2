using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IStudentReportService
{
    // Null when a chosen year, level, section or subject does not exist in this institution.
    Task<StudentReportPage?> GetAsync(StudentReport kind, StudentReportSearch search);

    // The file, recorded in the audit trail. Null in the same cases, and while there is no academic year.
    Task<byte[]?> ExportAsync(StudentReport kind, StudentReportSearch search, ExportFormat format);
}
