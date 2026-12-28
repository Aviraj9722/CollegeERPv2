using System.Globalization;
using ClosedXML.Excel;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public sealed class ReportFiles(
    AppDbContext db, ICurrentInstitution institution, IFileStorage files, IStringLocalizer<SharedResource> localizer) : IReportFiles
{
    public async Task<byte[]> CreateAsync(Report report, ExportFormat format) =>
        format == ExportFormat.Excel ? CreateExcel(report) : new ReportPdf(report, await ReadLogoAsync(), localizer).Create();

    private async Task<byte[]?> ReadLogoAsync()
    {
        var id = await db.Institutions.Where(i => i.Id == institution.Id).Select(i => i.LogoFileId).SingleAsync();
        if (id is null || await files.OpenAsync(id.Value) is not { } logo)
        {
            return null;
        }

        await using var content = logo.Content;
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory);
        return memory.ToArray();
    }

    private byte[] CreateExcel(Report report)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Report");
        var row = 1;
        // Text stays text, so leading zeros are kept and nothing a person typed can become a formula.
        void Write(int column, string text, bool bold = false)
        {
            var cell = sheet.Cell(row, column);
            cell.Style.NumberFormat.Format = "@";
            cell.SetValue(text);
            cell.Style.Font.Bold = bold;
        }

        Write(1, report.Institution, true);
        row++;
        Write(1, report.Title, true);
        foreach (var filter in report.Filters.Append(new ReportFilter(localizer["Date"], report.Date.ToString("dd MMM yyyy"))))
        {
            row++;
            Write(1, $"{filter.Name}: {filter.Value}");
        }

        row += 2;
        for (var i = 0; i < report.Columns.Count; i++)
        {
            Write(i + 1, report.Columns[i].Name, true);
            sheet.Column(i + 1).Width = 10 * report.Columns[i].Width;
        }

        foreach (var group in report.Groups)
        {
            row++;
            if (group.Name is not null)
            {
                Write(1, group.Name, true);
                row++;
            }

            foreach (var values in group.Rows)
            {
                for (var i = 0; i < values.Count; i++)
                {
                    if (report.Columns[i].IsNumber && int.TryParse(values[i], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                    {
                        sheet.Cell(row, i + 1).SetValue(number);
                    }
                    else
                    {
                        Write(i + 1, values[i]);
                    }
                }

                row++;
            }

            Write(1, localizer["Total: {0}", group.Rows.Count], true);
        }

        row += 2;
        Write(1, localizer["Grand total: {0}", report.Total], true);

        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
