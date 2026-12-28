using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using static CollegeERP.Tests.EnrolmentSteps;

namespace CollegeERP.Tests;

public sealed class TwoYearTests
{
    // The steps of docs/year-end-guide.md through the pages, for two institutions in the same application.
    [Fact]
    public async Task School_and_college_run_through_two_years_side_by_side()
    {
        using var app = await TestApp.StartAsync();
        var school = await StartAsync(app, "AAA", InstitutionType.School, "Primary", "Class 1", "{year}{number}");
        var college = await StartAsync(app, "BBB", InstitutionType.College, "B.Com", "First Year", "{yy}{programme}-{number}");
        await MoveAsync(app, school, "AAA", "Class 2");
        await MoveAsync(app, college, "BBB", "Second Year");

        await CheckAsync(app, school, "AAA", "Primary", "Class 1", "Class 2", ["20260001", "20260002", "20260003"], "20270001");
        await CheckAsync(app, college, "BBB", "B.Com", "First Year", "Second Year", ["26P1-0001", "26P1-0002", "26P1-0003"], "27P1-0001");
    }

    private static async Task<Browser> StartAsync(TestApp app, string code, InstitutionType type, string programme, string level, string pattern)
    {
        var admin = await app.SchoolAsync(code, programme, level);
        await app.WithDbAsync(async db =>
        {
            (await db.Institutions.SingleAsync(i => i.Code == code)).Type = type;
            return await db.SaveChangesAsync();
        });
        (await admin.PostAsync("/setup/number-formats", "/setup/number-formats", ("Input.Pattern", pattern), ("Input.Digits", "4"), ("Input.StartNumber", "1"),
            ("Input.ResetRule", "AcademicYear"), ("save", "true"))).ShouldRedirectTo("/setup/number-formats");
        var place = await PlaceAsync(app, code);
        foreach (var (name, roll) in new[] { ("Asha", "1"), ("Meena", "2"), ("Ravi", "3") })
        {
            var id = await app.AdmitAsync(admin, code, name);
            (await EnrolAsync(app, admin, code, id, place, more: [("Input.RollNumber", roll)])).ShouldRedirectTo($"/students/{id}");
        }

        return admin;
    }

    // Asha moves up, Meena repeats and Ravi leaves. Then Zoya joins the first level of the new year.
    private static async Task MoveAsync(TestApp app, Browser admin, string code, string nextLevel)
    {
        var first = Guid.Parse(await PlaceAsync(app, code));
        var zoya = await app.AdmitAsync(admin, code, "Zoya");
        await AddYearAsync(admin);
        var programme = await app.InInstitutionAsync(code, db => db.Programmes.Select(p => p.Id).SingleAsync());
        await admin.PostAsync($"/setup/programmes/{programme}", $"/setup/programmes/{programme}/levels",
            ("NewLevel.Name", nextLevel), ("NewLevel.Order", "2"), ("NewLevel.IsFinal", "true"));

        var enrolments = await app.InInstitutionAsync(code, db => db.Enrolments.Include(e => e.Student).ToDictionaryAsync(e => e.Student!.FirstName, e => e.Id));
        var page = $"/students/promotions/create?from={await YearAsync(app, code)}&level={first}";
        (await admin.PostAsync(page, page, ("Input.ToYearId", (await YearAsync(app, code, "2027-28")).ToString()),
            ($"Input.Outcomes[{enrolments["Asha"]}]", "Promoted"), ($"Input.Outcomes[{enrolments["Meena"]}]", "Repeating"), ($"Input.Outcomes[{enrolments["Ravi"]}]", "Left"),
            ("Input.LeavingDate", "2027-05-31"), ("Input.LeavingReason", "Moved"))).ShouldRedirectTo("/students/promotions");
        (await EnrolAsync(app, admin, code, zoya, first.ToString(), "2027-28", "2027-06-10")).ShouldRedirectTo($"/students/{zoya}");
        // Shows the message about Zoya, so that it is not on a report later.
        await admin.ReadAsync($"/students/{zoya}");
    }

    private static async Task CheckAsync(TestApp app, Browser admin, string code, string programme, string level, string nextLevel, string[] numbers, string newNumber)
    {
        Assert.Equal([("Asha", numbers[0]), ("Meena", numbers[1]), ("Ravi", numbers[2]), ("Zoya", newNumber)],
            (await app.InInstitutionAsync(code, db => db.Students.OrderBy(s => s.FirstName).Select(s => new { s.FirstName, s.EnrolmentNumber }).ToListAsync()))
                .Select(s => (s.FirstName, s.EnrolmentNumber!)));

        // The first year still shows the class as it was, without the one who left.
        var old = await admin.ReadAsync($"/students/reports/ClassList?year={await YearAsync(app, code)}");
        Assert.All([$"{programme} – {level}", "Asha", "Meena", numbers[0], numbers[1], "Grand total: 2"], text => Assert.Contains(text, old));
        Assert.All(["Ravi", "Zoya", $"<h2 class=\"h5\">{programme} – {nextLevel}</h2>"], text => Assert.DoesNotContain(text, old));

        var now = await admin.ReadAsync($"/students/reports/ClassList?year={await YearAsync(app, code, "2027-28")}");
        Assert.Contains("Grand total: 3", now);
        var parts = now.Split($"<h2 class=\"h5\">{programme} – {nextLevel}</h2>");
        Assert.Equal(2, parts.Length);
        Assert.All(["Meena", numbers[1], "Zoya", newNumber], text => Assert.Contains(text, parts[0]));
        Assert.All(["Asha", numbers[0], "Total: 1"], text => Assert.Contains(text, parts[1]));
    }
}
