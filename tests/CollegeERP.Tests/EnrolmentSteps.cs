using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

// What an office does before and around an enrolment, through the pages.
public static class EnrolmentSteps
{
    public static Task<Guid> YearAsync(TestApp app, string code, string name = "2026-27") =>
        app.InInstitutionAsync(code, db => db.AcademicYears.Where(y => y.Name == name).Select(y => y.Id).SingleAsync());

    public static Task AddYearAsync(Browser admin) =>
        admin.PostAsync("/setup/years", "/setup/years", ("New.Name", "2027-28"), ("New.StartDate", "2027-06-01"), ("New.EndDate", "2028-05-31"));

    public static async Task<string> PlaceAsync(TestApp app, string code) =>
        (await app.InInstitutionAsync(code, db => db.Levels.Select(l => l.Id).SingleAsync())).ToString();

    public static async Task<string> AddSectionAsync(TestApp app, Browser admin, string name, string capacity = "")
    {
        var level = await PlaceAsync(app, "AAA");
        await admin.PostAsync("/setup/sections", $"/setup/years/{await YearAsync(app, "AAA")}/sections", ("New.LevelId", level), ("New.Name", name), ("New.Capacity", capacity));
        return $"{level}_{await app.InInstitutionAsync("AAA", db => db.Sections.Where(s => s.Name == name).Select(s => s.Id).SingleAsync())}";
    }

    public static async Task<Guid[]> AddSubjectsAsync(TestApp app, Browser admin, params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
        {
            (await admin.PostAsync("/setup/subjects", "/setup/subjects", ("New.Name", names[i]), ("New.Code", "S" + (i + 1)), ("New.Kind", "Theory"))).ShouldRedirectTo("/setup/subjects");
        }

        return await app.InInstitutionAsync("AAA", db => db.Subjects.OrderBy(s => s.Code).Select(s => s.Id).ToArrayAsync());
    }

    public static async Task<HttpResponseMessage> AddGroupAsync(
        TestApp app, Browser admin, string name, int least, int most, Guid[] compulsory, Guid[] optional)
    {
        var url = $"/setup/years/{await YearAsync(app, "AAA")}/subject-groups/create";
        return await admin.PostAsync(url, url, [("Input.LevelId", await PlaceAsync(app, "AAA")), ("Input.Name", name),
            ("Input.ChooseMin", least.ToString()), ("Input.ChooseMax", most.ToString()),
            .. compulsory.Select(s => ($"Input.Subjects[{s}]", "Compulsory")), .. optional.Select(s => ($"Input.Subjects[{s}]", "Optional"))]);
    }

    public static async Task<HttpResponseMessage> EnrolAsync(TestApp app, Browser browser, string code, string student, string place,
        string year = "2026-27", string date = "2026-06-10", string? formPage = null, (string, string)[]? more = null) =>
        await browser.PostAsync(formPage ?? $"/students/{student}/enrol", $"/students/{student}/enrol?year={await YearAsync(app, code, year)}",
            [("Input.Place", place), ("Input.AdmissionDate", date), .. more ?? []]);

    public static Task<string?> NumberAsync(TestApp app, string student, string code = "AAA") =>
        app.InInstitutionAsync(code, db => db.Students.Where(s => s.Id == Guid.Parse(student)).Select(s => s.EnrolmentNumber).SingleAsync());

    public static async Task<string> StudentIdAsync(TestApp app, string name) =>
        (await app.InInstitutionAsync("AAA", db => db.Students.Where(s => s.FirstName == name).Select(s => s.Id).SingleAsync())).ToString();

    public static Task<Guid> EnrolmentIdAsync(TestApp app, string student) =>
        app.InInstitutionAsync("AAA", db => db.Enrolments.Where(e => e.StudentId == Guid.Parse(student)).Select(e => e.Id).SingleAsync());

    // Every enrolment in name order with its roll number, for example "Asha 1 Ravi -".
    public static async Task<string> RollsAsync(TestApp app)
    {
        var list = await app.InInstitutionAsync("AAA", db => db.Enrolments.Select(e => new { e.Student!.FirstName, e.RollNumber }).ToListAsync());
        return string.Join(" ", list.OrderBy(e => e.FirstName, StringComparer.OrdinalIgnoreCase).Select(e => $"{e.FirstName} {e.RollNumber?.ToString() ?? "-"}"));
    }

    public static async Task<string> SubjectsAsync(TestApp app, string student)
    {
        var names = await app.InInstitutionAsync("AAA", db => db.EnrolmentSubjects
            .Where(s => db.Students.Any(x => x.Id == s.StudentId && x.FirstName == student)).Select(s => s.Subject!.Name).ToListAsync());
        return string.Join(", ", names.Order(StringComparer.Ordinal));
    }
}
