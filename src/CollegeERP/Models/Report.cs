namespace CollegeERP.Models;

// One definition of a report. The page, the Excel file and the PDF file all show exactly this, so they cannot disagree.
// Every text is already in the language of the reader.
public sealed record Report(
    string Institution, string Title, DateOnly Date, IReadOnlyList<ReportFilter> Filters,
    IReadOnlyList<ReportColumn> Columns, IReadOnlyList<ReportGroup> Groups, int Total);

public sealed record ReportFilter(string Name, string Value);

// Width is the share of the page compared with the other columns.
public sealed record ReportColumn(string Name, double Width, bool IsNumber = false);

// Name is null for a report without groups. The total of a group is its number of rows.
public sealed record ReportGroup(string? Name, IReadOnlyList<IReadOnlyList<string>> Rows);
