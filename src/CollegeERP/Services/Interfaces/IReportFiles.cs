using CollegeERP.Models;

namespace CollegeERP.Services;

// Turns any report into a file. Every module with reports uses this.
public interface IReportFiles
{
    // A PDF file starts with the logo of the institution, if it has one.
    Task<byte[]> CreateAsync(Report report, ExportFormat format);
}
