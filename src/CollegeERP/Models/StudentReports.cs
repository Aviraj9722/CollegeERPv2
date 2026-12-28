using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public enum StudentReport
{
    [Display(Name = "Class list by roll number")] ClassList,
    [Display(Name = "Students by subject")] Subject,
    [Display(Name = "Students by category, caste and religion")] Category,
    [Display(Name = "Students by social reservation")] Reservation,
    [Display(Name = "Students by gender")] Gender
}

public enum CategoryGrouping
{
    [Display(Name = "Category")] Category,
    [Display(Name = "Caste")] Caste,
    [Display(Name = "Religion")] Religion
}

public enum ExportFormat
{
    [Display(Name = "Excel file")] Excel,
    [Display(Name = "PDF file")] Pdf
}

// The names are names of query values, so keep them short.
public sealed class StudentReportSearch
{
    // Empty for the year being viewed.
    public Guid? Year { get; set; }
    public Guid? Level { get; set; }
    public Guid? Section { get; set; }

    // Only for the report by subject.
    public Guid? Subject { get; set; }

    // Only for the report by category, caste and religion.
    public CategoryGrouping By { get; set; }
}

// Report is null while the institution has no academic year.
public sealed record StudentReportPage(
    StudentReport Kind, StudentReportSearch Search, Report? Report, IReadOnlyList<AcademicYear> Years,
    IReadOnlyList<Programme> Programmes, IReadOnlyList<Section> Sections, IReadOnlyList<Subject> Subjects);
