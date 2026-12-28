using System.Text.RegularExpressions;
using ClosedXML.Excel;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using static CollegeERP.Tests.EnrolmentSteps;

namespace CollegeERP.Tests;

public sealed class OwnWordsTests
{
    private static readonly (Word Word, string Own)[] Own =
    [
        (Word.Programme, "Zprog"), (Word.Level, "Zstandard"), (Word.Section, "Zdivision"), (Word.Term, "Zsem"),
        (Word.EnrolmentNumber, "Zregister"), (Word.RollNumber, "Zseat"), (Word.Guardian, "Zparent")
    ];

    // {level} is a code of the number format. "Term pattern" is the name of a setting, like "Subject group", and no word for a term.
    private static readonly Regex Usual = new(@"\b(?<!\{)(programme|level|section|term(?! pattern)|enrolment number|roll number|guardian)s?\b", RegexOptions.IgnoreCase);

    [Fact]
    public async Task Changed_words_are_everywhere_and_the_usual_ones_nowhere()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var other = await app.SchoolAsync("BBB");
        await admin.PostAsync("/setup/words", "/setup/words", Own.Select(w => ($"words[{w.Word}]", w.Own)).ToArray());
        await AddYearAsync(admin);
        var place = await AddSectionAsync(app, admin, "A");
        var subjects = await AddSubjectsAsync(app, admin, "English", "Art");
        await AddGroupAsync(app, admin, "General", 0, 1, subjects[..1], subjects[1..]);
        var student = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.Guardians[0].Name", "Ravi"));
        (await EnrolAsync(app, admin, "AAA", student, place, more: [("Input.RollNumber", "7")])).ShouldRedirectTo("/students/");
        var year = await YearAsync(app, "AAA");
        var (level, programme, enrolment, group) = await app.InInstitutionAsync("AAA", async db => ((await db.Levels.SingleAsync()).Id, (await db.Programmes.SingleAsync()).Id,
            (await db.Enrolments.SingleAsync()).Id, (await db.SubjectGroups.SingleAsync()).Id));

        // Some pages say it in a sentence that appears only when something is missing.
        string[] pages =
        [
            "/", "/setup", "/setup/years", $"/setup/years/{year}", $"/setup/years/{year}/calendar", "/setup/programmes", $"/setup/programmes/{programme}", $"/setup/levels/{level}",
            "/setup/sections", "/setup/subjects", "/setup/subject-groups", $"/setup/subject-groups/{group}", $"/setup/years/{year}/subject-groups/create", "/setup/number-formats",
            "/setup/required-documents", "/setup/admission-form", "/students", "/students/create", $"/students/{student}", $"/students/{student}/edit", $"/students/{student}/history",
            "/students/classes", $"/students/classes/{year}/{place}", $"/students/enrolments/{enrolment}", "/students/promotions", $"/students/promotions/create?from={year}&level={level}",
            "/students/reports", .. Enum.GetValues<StudentReport>().Select(r => $"/students/reports/{r}")
        ];
        var seen = "";
        var wrong = new List<string>();
        foreach (var page in pages)
        {
            var text = Regex.Replace(await admin.ReadAsync(page), "<(script|style).*?</\\1>|<[^>]*?(aria-label=\"([^\"]*)\")?[^>]*>", " $3 ", RegexOptions.Singleline);
            seen += text;
            wrong.AddRange(Usual.Matches(text).Select(m => $"{page}: {text[Math.Max(0, m.Index - 40)..Math.Min(text.Length, m.Index + 40)].ReplaceLineEndings(" ")}"));
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.All(Own, w => Assert.Contains(w.Own, seen));

        // Messages of forms.
        await admin.PostAsync("/setup/sections", $"/setup/years/{year}/sections", ("New.Name", "B"));
        Assert.Contains("The Zstandard field is required.", await admin.ReadAsync("/setup/sections"));
        await (await admin.PostAsync($"/students/enrolments/{enrolment}", $"/students/enrolments/{enrolment}", ("Input.Place", place), ("Input.AdmissionDate", "2026-06-10"), ("Input.RollNumber", "0")))
            .ShouldShowAsync("Zseat must be between 1 and 99999.");
        await (await admin.PostAsync($"/setup/years/{year}/subject-groups/create", $"/setup/years/{year}/subject-groups/create", ("Input.Name", "New"), ("Input.ChooseMin", "0"), ("Input.ChooseMax", "0")))
            .ShouldShowAsync("The Zstandard field is required.");

        // Printouts.
        var filters = new[] { ("year", year.ToString()), ("level", level.ToString()), ("section", place.Split('_')[1]) };
        var excel = await (await admin.PostAsync("/students/reports/Category", "/students/reports/Category/export", [.. filters, ("format", "Excel")])).Content.ReadAsStreamAsync();
        using var book = new XLWorkbook(excel);
        var cells = string.Join("\n", book.Worksheet(1).CellsUsed().Select(c => c.GetString()));
        var bytes = await (await admin.PostAsync("/students/reports/Category", "/students/reports/Category/export", [.. filters, ("format", "Pdf")])).Content.ReadAsByteArrayAsync();
        using var pdf = PdfDocument.Open(bytes);
        var print = string.Concat(pdf.GetPages().SelectMany(p => p.Letters).Select(l => l.Value));
        foreach (var word in new[] { "Zstandard", "Zdivision", "Zregister", "Zseat" })
        {
            Assert.Contains(word, cells);
            Assert.Contains(word, print);
        }

        Assert.DoesNotMatch(Usual, cells);

        // The other institution still has the usual words.
        foreach (var page in new[] { "/setup", "/students", "/students/create", "/setup/sections" })
        {
            var text = await other.ReadAsync(page);
            Assert.DoesNotContain("Zstandard", text);
            Assert.Matches("Level|Section", text);
        }
    }
}
