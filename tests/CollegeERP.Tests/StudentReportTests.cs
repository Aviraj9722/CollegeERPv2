using System.Net;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using SkiaSharp.HarfBuzz;
using UglyToad.PdfPig;

namespace CollegeERP.Tests;

public sealed class StudentReportTests
{
    private const string Reports = "/students/reports";

    // Asha and Ravi in A, Meena in B, Omkar in Class 2 A. Lata left and Tara was cancelled, so no report may show them.
    private static async Task<PromotionSchool> PrepareAsync(TestApp app)
    {
        var school = await PromotionSchool.CreateAsync(app);
        await school.AddStudentsAsync(2, "A", roll: true);
        await school.AddStudentsAsync(1, "B", roll: true);
        await school.AddStudentsAsync(1, "A", "Class 2", roll: true);
        await school.AddStudentsAsync(2, "B");
        await app.InInstitutionAsync("AAA", async db =>
        {
            var english = new Subject { Name = "English", Code = "ENG" };
            var music = new Subject { Name = "Music", Code = "MUS" };
            db.AddRange(english, music);
            var s = await db.Students.Include(x => x.Enrolments).OrderBy(x => x.FirstName).ToListAsync();
            void Fill(int i, string name, Gender gender, string? category, string? caste, string? religion, string[] reservations, params Subject[] subjects)
            {
                (s[i].FirstName, s[i].Gender, s[i].Category, s[i].Caste, s[i].Religion) = (name, gender, category, caste, religion);
                s[i].EnrolmentNumber = $"000{i + 1}";
                s[i].Mobile = $"098220000{i}";
                s[i].Reservations.AddRange(reservations.Select(r => new StudentReservation { Reservation = r }));
                s[i].Enrolments[0].Subjects.AddRange(subjects.Select(x => new EnrolmentSubject { StudentId = s[i].Id, SubjectId = x.Id }));
            }

            Fill(0, "Asha", Gender.Female, "OBC", "Mali", "Hindu", ["Sports", "Orphan"], english, music);
            Fill(1, "Ravi", Gender.Male, "SC", "Matang", "Hindu", [], english);
            Fill(2, "Meena", Gender.Female, "OBC", "Teli", "Jain", ["Sports"], english);
            Fill(3, "Omkar", Gender.Male, null, null, null, [], music);
            Fill(4, "Lata", Gender.Female, "OBC", "Mali", "Hindu", ["Sports"], english, music);
            Fill(5, "Tara", Gender.Female, "OBC", "Mali", "Hindu", ["Sports"], english, music);
            s[4].Enrolments[0].Outcome = EnrolmentOutcome.Left;
            s[5].Status = StudentStatus.Cancelled;
            return await db.SaveChangesAsync();
        });
        return school;
    }

    [Theory]
    [InlineData("ClassList", "Primary – Class 1 – A: Asha Ravi | Primary – Class 1 – B: Meena | Primary – Class 2 – A: Omkar", 4)]
    [InlineData("Subject", "English (ENG): Asha Ravi Meena | Music (MUS): Asha Omkar", 4)]
    [InlineData("Category", "OBC: Asha Meena | SC: Ravi | Not filled in: Omkar", 4)]
    [InlineData("Category?by=Caste", "Mali: Asha | Matang: Ravi | Teli: Meena | Not filled in: Omkar", 4)]
    [InlineData("Category?by=Religion", "Hindu: Asha Ravi | Jain: Meena | Not filled in: Omkar", 4)]
    [InlineData("Reservation", "Orphan: Asha | Sports: Asha Meena", 2)]
    [InlineData("Gender", "Female: Asha Meena | Male: Ravi Omkar", 4)]
    public async Task Report_is_right_and_the_same_on_the_page_in_Excel_and_in_PDF(string report, string expected, int total)
    {
        using var app = await TestApp.StartAsync();
        var admin = (await PrepareAsync(app)).Admin;
        var page = await admin.ReadAsync($"{Reports}/{report}");
        var screen = ReadPage(page);
        Assert.Equal(expected, string.Join(" | ", screen.Groups.Select(g => $"{g.Name}: {string.Join(" ", g.Rows.Select(r => r[2]))}")));
        Assert.All(screen.Groups, g => Assert.Equal($"Total: {g.Rows.Count}", g.Total));
        Assert.Contains($"Grand total: {total}", page);

        // Everything below the headings, cell by cell.
        var cells = screen.Groups.SelectMany(g => new[] { g.Name }.Concat(g.Rows.SelectMany(r => r)).Append(g.Total))
            .Append($"Grand total: {total}").Where(c => c != "").ToList();
        var (excel, headings) = ReadExcel(await ExportAsync(admin, report, "Excel"));
        Assert.Equal(cells, excel);
        Assert.Equal(screen.Headings, headings);
        var pdf = ReadPdf(await ExportAsync(admin, report, "Pdf"));
        Assert.Contains(Squeeze(string.Concat(screen.Headings) + string.Concat(cells)), pdf);
    }

    [Fact]
    public async Task Filters_limit_the_rows_and_are_named_in_the_files()
    {
        using var app = await TestApp.StartAsync();
        var school = await PrepareAsync(app);
        var music = await app.InInstitutionAsync("AAA", db => db.Subjects.Where(s => s.Name == "Music").Select(s => s.Id).SingleAsync());
        var query = $"?level={await school.LevelAsync("Class 1")}&section={await school.SectionAsync("2026-27", "Class 1", "A")}&subject={music}";
        var group = Assert.Single(ReadPage(await school.Admin.ReadAsync($"{Reports}/Subject{query}")).Groups);
        Assert.Equal("Asha", Assert.Single(group.Rows)[2]);

        var today = AuditService.ToIndia(DateTime.UtcNow).ToString("dd MMM yyyy", new System.Globalization.CultureInfo("en-IN"));
        string[] head = ["AAA School", "Students by subject", "Academic year: 2026-27", "Level: Primary – Class 1", "Section: Class 1 – A", "Subject: Music", $"Date: {today}"];
        using var book = Open(await ExportAsync(school.Admin, "Subject" + query, "Excel"));
        Assert.Equal(head, Enumerable.Range(1, head.Length).Select(r => book.Worksheet(1).Cell(r, 1).GetString()));
        Assert.StartsWith(Regex.Replace(string.Concat(head), @"\s", ""), Regex.Replace(ReadPdf(await ExportAsync(school.Admin, "Subject" + query, "Pdf")), @"^Page1of1", ""));

        // A section of another year no longer counts, and the other year has nobody yet.
        var next = await school.Admin.ReadAsync($"{Reports}/Subject{query}&year={await school.YearAsync("2027-28")}");
        Assert.Contains("No enrolled students match these choices.", next);
        Assert.Contains("Grand total: 0", next);
    }

    [Fact]
    public async Task Excel_keeps_leading_zeros_and_never_makes_a_formula()
    {
        using var app = await TestApp.StartAsync();
        var admin = (await PrepareAsync(app)).Admin;
        await app.InInstitutionAsync("AAA", async db =>
        {
            (await db.Students.SingleAsync(s => s.FirstName == "Asha")).FirstName = "=1+1";
            return await db.SaveChangesAsync();
        });
        using var book = Open(await ExportAsync(admin, "ClassList", "Excel"));
        var cells = book.Worksheet(1).CellsUsed().ToList();
        Assert.All(cells, c => Assert.False(c.HasFormula));
        Assert.All(["0001", "0982200000", "=1+1"], text => Assert.Contains(cells, c => c.Value.IsText && c.GetString() == text));
        // Roll numbers can be sorted as numbers.
        Assert.Contains(cells, c => c.Address.ColumnNumber == 1 && c.Value.IsNumber);
    }

    [Fact]
    public async Task Long_report_continues_on_more_pages_without_losing_anybody()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        await school.AddStudentsAsync(90, "A", roll: true);
        using var pdf = PdfDocument.Open(await ExportAsync(school.Admin, "ClassList", "Pdf"));
        Assert.True(pdf.NumberOfPages > 1);
        var pages = pdf.GetPages().Select(p => Squeeze(string.Concat(p.Letters.Select(l => l.Value)))).ToList();
        for (var i = 0; i < pages.Count; i++)
        {
            Assert.Contains($"Page{i + 1}of{pages.Count}", pages[i]);
            Assert.Contains("RollnumberEnrolmentnumberName", pages[i]);
        }

        Assert.All(Enumerable.Range(1, 90), n => Assert.Single(Regex.Matches(string.Concat(pages), $"Student{n:00}")));
        Assert.Contains("Total:90Grandtotal:90", pages[^1]);
    }

    [Theory]
    [InlineData("क्षितिज")]
    [InlineData("ज्ञानेश्वरी कुलकर्णी")]
    [InlineData("श्रद्धा प्रज्ञा हर्षवर्धन")]
    [InlineData("कृष्णा त्र्यंबक ॲड. बाळासाहेब")]
    [InlineData("अद्वितीय सिंह चौहान")]
    public void Marathi_and_Hindi_letters_are_in_the_font_and_joined(string name)
    {
        using var stream = typeof(ReportPdf).Assembly.GetManifestResourceStream("CollegeERP.Fonts.Mukta-Regular.ttf")!;
        using var typeface = SKTypeface.FromStream(stream);
        using var shaper = new SKShaper(typeface);
        using var font = new SKFont(typeface, 10);
        var glyphs = shaper.Shape(name, font).Codepoints;
        // Glyph 0 is the empty box of a missing letter. No virama may be left standing alone: that is what broken joining looks like.
        Assert.DoesNotContain(0u, glyphs);
        Assert.DoesNotContain((uint)font.GetGlyph(0x094D), glyphs);
    }

    [Fact]
    public void Text_is_split_where_the_script_changes()
    {
        Assert.Equal(["Class 1 – ", "आशा पाटील (", "A)"], ReportPdf.SplitScripts("Class 1 – आशा पाटील (A)"));
        Assert.Equal(["क्\u200dष 12"], ReportPdf.SplitScripts("क्\u200dष 12"));
        Assert.Equal(["12-34"], ReportPdf.SplitScripts("12-34"));
        Assert.Empty(ReportPdf.SplitScripts(""));
    }

    [Fact]
    public async Task Regional_names_and_translated_texts_are_in_every_version()
    {
        using var app = await TestApp.StartAsync();
        var admin = (await PrepareAsync(app)).Admin;
        Assert.DoesNotContain("Name in regional language", await admin.ReadAsync($"{Reports}/Gender"));
        await app.InInstitutionAsync("AAA", async db =>
        {
            (await db.Students.SingleAsync(s => s.FirstName == "Asha")).RegionalName = "ज्ञानेश्वरी पाटील";
            return await db.SaveChangesAsync();
        });
        await admin.ChooseAsync("mr");
        Assert.Contains("<td>ज्ञानेश्वरी पाटील</td>", await admin.ReadAsync($"{Reports}/Gender"));
        var (cells, _) = ReadExcel(await ExportAsync(admin, "Gender", "Excel"));
        Assert.Contains("ज्ञानेश्वरी पाटील", cells);
        Assert.Contains("एकूण बेरीज: 4", cells);
        using var pdf = PdfDocument.Open(await ExportAsync(admin, "Gender", "Pdf"));
        Assert.All(pdf.GetPage(1).Letters, l => Assert.Contains("Mukta", l.FontName));
    }

    [Fact]
    public async Task Only_people_with_the_module_can_open_or_export()
    {
        using var app = await TestApp.StartAsync();
        var admin = (await PrepareAsync(app)).Admin;
        var accountant = await app.FirstSignInAsync("AAA", "money", await admin.AddUserAsync("money", "Accountant"));
        var staff = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        foreach (var person in new[] { accountant, staff })
        {
            foreach (var page in Enum.GetNames<StudentReport>().Select(k => $"{Reports}/{k}").Append(Reports))
            {
                (await person.GetAsync(page)).ShouldRedirectTo("/access-denied");
            }

            (await person.PostAsync("/account/profile", $"{Reports}/Category/export", ("format", "Excel"))).ShouldRedirectTo("/access-denied");
        }

        Assert.DoesNotContain(Reports, await accountant.ReadAsync("/students"));
        Assert.Equal(0, await ExportsAsync(app));

        var clerk = await app.UserIdAsync("AAA", "clerk");
        await admin.PostAsync($"/institution/users/{clerk}", $"/institution/users/{clerk}", ("Input.FullName", "User clerk"), ("Input.Roles", "Staff"), ("Input.Modules", "Students"));
        Assert.Contains("Asha", await staff.ReadAsync($"{Reports}/Category"));
        (await staff.GetAsync($"{Reports}/Category/history")).ShouldRedirectTo("/access-denied");
    }

    [Fact]
    public async Task Every_export_is_recorded_with_its_filters_and_looking_is_not()
    {
        using var app = await TestApp.StartAsync();
        var school = await PrepareAsync(app);
        await school.Admin.ReadAsync($"{Reports}/Category");
        Assert.Equal(0, await ExportsAsync(app));

        await ExportAsync(school.Admin, $"Category?by=Religion&level={await school.LevelAsync("Class 1")}", "Pdf");
        await ExportAsync(school.Admin, "Category", "Excel");
        Assert.Equal(2, await ExportsAsync(app));
        var history = await school.Admin.ReadAsync($"{Reports}/Category/history");
        Assert.All(["AAA Admin", "Exported", "File type: PDF file", "File type: Excel file", "Academic year: 2026-27", "Level: Primary, Class 1", "Group by: Religion"],
            text => Assert.Contains(text, history));
        Assert.Contains("No changes have been recorded yet.", await school.Admin.ReadAsync($"{Reports}/Gender/history"));
    }

    [Fact]
    public async Task Another_institution_sees_nothing_and_its_choices_are_not_found()
    {
        using var app = await TestApp.StartAsync();
        var school = await PrepareAsync(app);
        await ExportAsync(school.Admin, "Category", "Excel");
        var stranger = await app.SchoolAsync("BBB");
        foreach (var kind in Enum.GetNames<StudentReport>())
        {
            Assert.Contains("Grand total: 0", await stranger.ReadAsync($"{Reports}/{kind}"));
        }

        Assert.DoesNotContain("AAA", await stranger.ReadAsync($"{Reports}/Category/history"));
        var subject = await app.InInstitutionAsync("AAA", db => db.Subjects.Select(s => s.Id).FirstAsync());
        foreach (var choice in new[]
        {
            $"year={await school.YearAsync("2026-27")}", $"level={await school.LevelAsync("Class 1")}",
            $"section={await school.SectionAsync("2026-27", "Class 1", "A")}", $"subject={subject}", $"level={Guid.NewGuid()}", "level=wrong"
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Reports}/Subject?{choice}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"{Reports}/Subject", $"{Reports}/Subject/export?{choice}", ("format", "Pdf"))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Reports}/Nothing")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Reports}/99")).StatusCode);
    }

    [Fact]
    public async Task Institution_without_a_year_gets_an_explanation()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await app.SetStudentsModuleAsync("AAA", true);
        Assert.Contains("There are no classes yet.", await admin.ReadAsync($"{Reports}/ClassList"));
    }

    private static Task<int> ExportsAsync(TestApp app) =>
        app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync(e => e.Action == AuditAction.Exported));

    private static async Task<byte[]> ExportAsync(Browser browser, string report, string format)
    {
        var parts = report.Split('?');
        var response = await browser.PostAsync($"{Reports}/{report}", $"{Reports}/{parts[0]}/export" + (parts.Length > 1 ? "?" + parts[1] : ""), ("format", format));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.EndsWith(format == "Excel" ? ".xlsx" : ".pdf", response.Content.Headers.ContentDisposition!.FileName);
        return await response.Content.ReadAsByteArrayAsync();
    }

    private sealed record Shown(string Name, List<List<string>> Rows, string Total);

    private static (List<string> Headings, List<Shown> Groups) ReadPage(string html)
    {
        static List<string> Cells(string row, string tag) => Regex.Matches(row, $"<{tag}(?: [^>]*)?>(.*?)</{tag}>").Select(m => m.Groups[1].Value).ToList();
        var groups = Regex.Matches(html, "<h2 class=\"h5\">(.*?)</h2>.*?<tbody>(.*?)</tbody>.*?<tfoot>(.*?)</tfoot>", RegexOptions.Singleline)
            .Select(m => new Shown(m.Groups[1].Value, Regex.Matches(m.Groups[2].Value, "<tr>(.*?)</tr>").Select(r => Cells(r.Value, "td")).ToList(), Cells(m.Groups[3].Value, "th").Single())).ToList();
        return (Cells(Regex.Match(html, "<thead>(.*?)</thead>").Value, "th"), groups);
    }

    private static XLWorkbook Open(byte[] file) => new(new MemoryStream(file));

    // The headings, and every cell below them.
    private static (List<string> Cells, List<string> Headings) ReadExcel(byte[] file)
    {
        using var book = Open(file);
        var rows = book.Worksheet(1).RowsUsed().Select(r => r.CellsUsed().Select(c => c.GetFormattedString()).Where(c => c != "").ToList()).ToList();
        var heading = rows.FindIndex(r => r.Count > 1);
        return (rows.Skip(heading + 1).SelectMany(r => r).ToList(), rows[heading]);
    }

    private static string ReadPdf(byte[] file)
    {
        using var pdf = PdfDocument.Open(file);
        return Squeeze(string.Concat(pdf.GetPages().SelectMany(p => p.Letters).Select(l => l.Value)));
    }

    // Long texts are broken over lines in the PDF, which loses the space, and "fi" is drawn as one letter.
    private static string Squeeze(string text) => Regex.Replace(text.Normalize(System.Text.NormalizationForm.FormKC), @"\s", "");
}
