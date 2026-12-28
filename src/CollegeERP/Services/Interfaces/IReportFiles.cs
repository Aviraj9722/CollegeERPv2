using CollegeERP.Models;

namespace CollegeERP.Services;

// Turns any report into a file. Every module with reports uses this.
public interface IReportFiles
{
    byte[] Create(Report report, ExportFormat format);
}
