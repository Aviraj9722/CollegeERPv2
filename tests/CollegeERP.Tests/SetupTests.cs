using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class SetupTests
{
    [Fact]
    public async Task School_and_college_structures_can_both_be_saved()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA", "Secondary", "Class 8");
        await admin.PostAsync("/setup/programmes", "/setup/term-patterns", ("NewPattern.Name", "Semester"), ("NewPattern.TermCount", "2"));
        var semester = await app.InInstitutionAsync("AAA", db => db.TermPatterns.SingleAsync(p => p.Name == "Semester"));
        await admin.PostAsync("/setup/programmes", "/setup/programmes",
            ("NewProgramme.Name", "BSc"), ("NewProgramme.Code", "BSC"), ("NewProgramme.TermPatternId", semester.Id.ToString()));
        var bsc = await app.InInstitutionAsync("AAA", db => db.Programmes.SingleAsync(p => p.Code == "BSC"));
        foreach (var (name, order) in new[] { ("First Year", "1"), ("Second Year", "2"), ("Third Year", "3") })
        {
            await admin.PostAsync($"/setup/programmes/{bsc.Id}", $"/setup/programmes/{bsc.Id}/levels", ("NewLevel.Name", name), ("NewLevel.Order", order));
        }

        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync());
        var class8 = await app.InInstitutionAsync("AAA", db => db.Levels.SingleAsync(l => l.Name == "Class 8"));
        foreach (var name in new[] { "A", "B" })
        {
            await admin.PostAsync("/setup/sections", $"/setup/years/{year.Id}/sections", ("New.LevelId", class8.Id.ToString()), ("New.Name", name));
        }

        // Both patterns run in the same year, and the semesters divide it without a gap.
        var terms = await app.InInstitutionAsync("AAA", db => db.Terms.OrderBy(t => t.Name).ToListAsync());
        Assert.Equal(["Annual", "Semester 1", "Semester 2"], terms.Select(t => t.Name));
        Assert.Equal((year.StartDate, year.EndDate), (terms[0].StartDate, terms[0].EndDate));
        Assert.Equal((year.StartDate, year.EndDate), (terms[1].StartDate, terms[2].EndDate));
        Assert.Equal(terms[1].EndDate.AddDays(1), terms[2].StartDate);
        Assert.Equal(2, await app.InInstitutionAsync("AAA", db => db.Sections.CountAsync()));
        Assert.Equal(3, await app.InInstitutionAsync("AAA", db => db.Levels.CountAsync(l => l.ProgrammeId == bsc.Id)));
        Assert.Contains("Class 8", await admin.ReadAsync("/setup/sections"));
    }

    [Fact]
    public async Task Overlapping_year_is_refused_and_named()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var response = await admin.PostAsync("/setup/years", "/setup/years",
            ("New.Name", "2027-28"), ("New.StartDate", "2027-05-31"), ("New.EndDate", "2028-05-30"));
        await response.ShouldShowAsync("These dates overlap 2026-27, from 01 Jun 2026 to 31 May 2027.");
        await response.ShouldShowAsync("value=\"2027-05-31\"");
        await AddYearAsync(admin, "2027-28", "2027-06-01", "2028-05-31");
        Assert.Equal(["2026-27"], await app.InInstitutionAsync("AAA", db => db.AcademicYears.Where(y => y.IsCurrent).Select(y => y.Name).ToListAsync()));
        Assert.Equal(2, await app.InInstitutionAsync("AAA", db => db.AcademicYears.CountAsync()));
    }

    [Fact]
    public async Task Closed_year_refuses_changes_until_it_is_reopened_with_a_reason()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync());
        var level = await app.InInstitutionAsync("AAA", db => db.Levels.SingleAsync());
        var term = await app.InInstitutionAsync("AAA", db => db.Terms.SingleAsync());
        var page = $"/setup/years/{year.Id}";
        await admin.PostAsync(page, page + "/close");

        (string, (string, string)[])[] changes =
        [
            (page, [("Input.Name", "Changed"), ("Input.StartDate", "2026-06-01"), ("Input.EndDate", "2027-05-31")]),
            (page + "/terms", [("terms[0].Id", term.Id.ToString()), ("terms[0].Name", "Changed"), ("terms[0].StartDate", "2026-06-01"), ("terms[0].EndDate", "2027-05-31")]),
            (page + "/sections", [("New.LevelId", level.Id.ToString()), ("New.Name", "A")])
        ];
        foreach (var (path, fields) in changes)
        {
            await admin.PostAsync(page, path, fields);
            Assert.Contains("The academic year 2026-27 is closed.", await admin.ReadAsync(page));
        }

        // A new admission into the closed year is refused too.
        var student = await app.StudentFieldsAsync("AAA", "Asha");
        await (await admin.PostAsync("/students/create", "/students/create", student)).ShouldShowAsync("The academic year 2026-27 is closed.");
        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.Students.CountAsync()));

        await admin.PostAsync(page, page + "/reopen", ("Reason", ""));
        Assert.True((await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync())).IsClosed);
        await admin.PostAsync(page, page + "/reopen", ("Reason", "Late result"));
        foreach (var (path, fields) in changes)
        {
            await admin.PostAsync(page, path, fields);
        }

        var changed = await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync());
        Assert.Equal(("Changed", "Late result"), (changed.Name, changed.ReopenReason));
        Assert.Equal("Changed", await app.InInstitutionAsync("AAA", db => db.Terms.Select(t => t.Name).SingleAsync()));
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.Sections.CountAsync()));
    }

    [Fact]
    public async Task Another_year_can_be_viewed_and_is_clearly_shown()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await app.AdmitAsync(admin, "AAA", "Asha");
        await AddYearAsync(admin, "2027-28", "2027-06-01", "2028-05-31");
        var next = await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync(y => y.Name == "2027-28"));
        await admin.PostAsync(  "/setup/sections", "/academic-year", ("year", next.Id.ToString()), ("returnUrl", "/setup/sections"));
        Assert.Contains("You are looking at 2027-28, which is not the current year.", await admin.ReadAsync("/setup/sections"));
        Assert.DoesNotContain("Asha", await admin.ReadAsync("/students"));
        Assert.Contains("Asha", await admin.ReadAsync("/students?year=all"));
    }

    [Fact]
    public async Task Terms_must_stay_inside_the_year_and_not_overlap()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.PostAsync("/setup/programmes", "/setup/term-patterns", ("NewPattern.Name", "Semester"), ("NewPattern.TermCount", "2"));
        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.SingleAsync());
        var terms = await app.InInstitutionAsync("AAA", db => db.Terms.Where(t => t.TermPattern!.Name == "Semester").OrderBy(t => t.Order).ToListAsync());
        var page = $"/setup/years/{year.Id}";
        foreach (var (start, message) in new[]
        {
            ("2026-05-01", "Semester 1 must end after it starts and stay inside the academic year."),
            ("2026-06-01", "Semester 1 and Semester 2 overlap.")
        })
        {
            await admin.PostAsync(page, page + "/terms", ("terms[0].Id", terms[0].Id.ToString()), ("terms[0].Name", "Semester 1"),
                ("terms[0].StartDate", start), ("terms[0].EndDate", "2027-01-31"));
            Assert.Contains(message, await admin.ReadAsync(page));
        }

        Assert.Equal(terms[0].EndDate, await app.InInstitutionAsync("AAA", db => db.Terms.Where(t => t.Id == terms[0].Id).Select(t => t.EndDate).SingleAsync()));
    }

    [Fact]
    public async Task Records_in_use_cannot_be_deleted_but_can_be_made_inactive()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await app.AdmitAsync(admin, "AAA", "Asha");
        var (programme, level, pattern) = await app.InInstitutionAsync("AAA", async db =>
            ((await db.Programmes.SingleAsync()).Id, (await db.Levels.SingleAsync()).Id, (await db.TermPatterns.SingleAsync()).Id));
        await admin.PostAsync($"/setup/levels/{level}", $"/setup/levels/{level}/delete");
        Assert.Contains("Class 1 is in use, so it cannot be deleted. Make it inactive instead.", await admin.ReadAsync($"/setup/levels/{level}"));
        await admin.PostAsync($"/setup/programmes/{programme}", $"/setup/programmes/{programme}/delete");
        Assert.Contains("Primary is in use", await admin.ReadAsync($"/setup/programmes/{programme}"));
        await admin.PostAsync("/setup/programmes", $"/setup/term-patterns/{pattern}/delete");
        Assert.Contains("Annual is in use", await admin.ReadAsync("/setup/programmes"));

        await admin.PostAsync($"/setup/levels/{level}", $"/setup/levels/{level}/status", ("active", "false"));
        Assert.DoesNotContain($"value=\"{level}\"", await admin.ReadAsync("/students/create"));
        await (await admin.PostAsync("/students/create", "/students/create", await app.StudentFieldsAsync("AAA", "Usha")))
            .ShouldShowAsync("Choose a value for Level from the list.");

        // Not in use: a new level can be deleted.
        await admin.PostAsync($"/setup/programmes/{programme}", $"/setup/programmes/{programme}/levels", ("NewLevel.Name", "Class 2"), ("NewLevel.Order", "2"));
        var unused = await app.InInstitutionAsync("AAA", db => db.Levels.Where(l => l.Name == "Class 2").Select(l => l.Id).SingleAsync());
        await admin.PostAsync($"/setup/levels/{unused}", $"/setup/levels/{unused}/delete");
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.Levels.CountAsync()));
    }

    [Fact]
    public async Task Own_words_appear_on_menus_and_forms_of_that_institution_only()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var other = await app.SchoolAsync("BBB");
        await admin.PostAsync("/setup/words", "/setup/words", ("words[Level]", "Standard"), ("words[Guardian]", "Palak"));
        foreach (var page in new[] { "/setup", "/students", "/students/create" })
        {
            Assert.Contains("Standard", await admin.ReadAsync(page));
            Assert.DoesNotContain("Standard", await other.ReadAsync(page));
        }

        Assert.Contains("Palak", await admin.ReadAsync("/students/create"));
        // Messages use the word as well.
        var response = await admin.PostAsync("/students/create", "/students/create", ("Input.FirstName", "Asha"), ("send", "true"));
        Assert.Contains("The Standard field is required.", await admin.ReadAsync(response.Headers.Location!.OriginalString));

        await admin.PostAsync("/setup/words", "/setup/words/usual", ("setup", "degree-college"));
        Assert.Contains("Course and Year", await admin.ReadAsync("/setup"));
        await admin.PostAsync("/setup/words", "/setup/words", ("words[Level]", ""), ("words[Programme]", ""));
        Assert.Contains("Programme and Level", await admin.ReadAsync("/setup"));
    }

    [Fact]
    public async Task Inactive_list_value_stays_on_old_students_and_is_not_offered_to_new_ones()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        const string page = "/setup/lists/Category";
        await admin.PostAsync(page, page, ("New.Values", "Open\r\nOBC\r\n\r\nSC"));
        Assert.Equal(["Open", "OBC", "SC"], await ValuesAsync());
        await admin.PostAsync(page, page, ("New.Values", "obc"));
        Assert.Contains("obc already exists.", await admin.ReadAsync(page));

        var student = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.Category", "OBC"));
        var obc = await app.InInstitutionAsync("AAA", db => db.LookupValues.Where(v => v.Value == "OBC").Select(v => v.Id).SingleAsync());
        await admin.PostAsync(page, $"/setup/list-values/{obc}/move", ("up", "true"));
        Assert.Equal(["OBC", "Open", "SC"], await ValuesAsync());
        await admin.PostAsync(page, $"/setup/list-values/{obc}/status", ("active", "false"));

        Assert.DoesNotContain("<option value=\"OBC\"", await admin.ReadAsync("/students/create"));
        await (await admin.PostAsync("/students/create", "/students/create", await app.StudentFieldsAsync("AAA", "Usha", ("Input.Category", "OBC"))))
            .ShouldShowAsync("Choose a value for Category from the list.");
        (await admin.PostAsync($"/students/{student}/edit", $"/students/{student}/edit", await app.StudentFieldsAsync("AAA", "Asha", ("Input.Category", "OBC"))))
            .ShouldRedirectTo($"/students/{student}");
        Assert.Contains("OBC", await admin.ReadAsync($"/students/{student}"));

        Task<List<string>> ValuesAsync() => app.InInstitutionAsync("AAA", db => db.LookupValues.OrderBy(v => v.Order).Select(v => v.Value).ToListAsync());
    }

    [Theory]
    [InlineData("Text", "Route 5", null)]
    [InlineData("Number", "12.5", "twelve")]
    [InlineData("Date", "2026-07-01", "01/07/2026")]
    [InlineData("YesNo", "Yes", "Perhaps")]
    [InlineData("List", "Red", "Blue")]
    public async Task Required_extra_field_is_asked_and_checked(string kind, string right, string? wrong)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.PostAsync("/setup/admission-form", "/setup/extra-fields",
            ("New.Label", "My field"), ("New.Kind", kind), ("New.IsRequired", "true"), ("New.Options", "Red\r\nGreen"));
        var id = await app.InInstitutionAsync("AAA", db => db.CustomFields.Select(f => f.Id).SingleAsync());
        Assert.Contains("My field", await admin.ReadAsync("/students/create"));
        var fields = await app.StudentFieldsAsync("AAA", "Asha");
        if (wrong is not null)
        {
            await (await admin.PostAsync("/students/create", "/students/create", [.. fields, ($"Input.Extra[{id}]", wrong)]))
                .ShouldShowAsync("The value is not valid for My field.");
        }

        var response = await admin.PostAsync("/students/create", "/students/create", [.. fields, ("send", "true")]);
        var draft = response.Headers.Location!.OriginalString;
        Assert.Contains("The My field field is required.", await admin.ReadAsync(draft));
        var edit = draft.Split('?')[0];
        (await admin.PostAsync(edit, edit, [.. fields, ($"Input.Extra[{id}]", right), ("send", "true")])).ShouldRedirectTo("/students/");
        var student = await app.InInstitutionAsync("AAA", db => db.Students.Include(s => s.CustomValues).SingleAsync());
        Assert.Equal((StudentStatus.Submitted, right), (student.Status, student.CustomValues.Single().Value));

        // No longer asked, but the saved value is kept.
        await admin.PostAsync("/setup/admission-form", $"/setup/extra-fields/{id}", ("active", "false"));
        Assert.DoesNotContain("My field", await admin.ReadAsync(edit));
        await admin.PostAsync(edit, edit, fields);
        Assert.Contains("My field", await admin.ReadAsync($"/students/{student.Id}"));
    }

    [Fact]
    public async Task Hidden_field_disappears_and_keeps_its_value_and_required_field_is_needed()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var student = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.HusbandName", "Ravi"));
        await admin.PostAsync("/setup/admission-form", "/setup/admission-form", ("rules[HusbandName]", "Hidden"), ("rules[LastName]", "Required"));
        var edit = $"/students/{student}/edit";
        Assert.DoesNotContain("Husband's name", await admin.ReadAsync(edit));

        // A submitted student cannot lose a required field.
        await (await admin.PostAsync(edit, edit, await app.StudentFieldsAsync("AAA", "Asha"))).ShouldShowAsync("The Last name field is required.");
        await admin.PostAsync(edit, edit, await app.StudentFieldsAsync("AAA", "Asha", ("Input.LastName", "Patil"), ("Input.HusbandName", "Changed")));
        var saved = await app.InInstitutionAsync("AAA", db => db.Students.SingleAsync());
        Assert.Equal(("Patil", "Ravi"), (saved.LastName, saved.HusbandName));
    }

    [Fact]
    public async Task Setup_of_another_institution_is_not_found()
    {
        using var app = await TestApp.StartAsync();
        await app.SchoolAsync("AAA");
        var stranger = await app.InstitutionAdminAsync("BBB");
        var ids = await app.InInstitutionAsync("AAA", async db => new[]
        {
            $"years/{(await db.AcademicYears.SingleAsync()).Id}", $"programmes/{(await db.Programmes.SingleAsync()).Id}", $"levels/{(await db.Levels.SingleAsync()).Id}"
        });
        foreach (var id in ids)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/setup/{id}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup", $"/setup/{ids[0]}/close")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup", $"/setup/{ids[2]}/status", ("active", "false"))).StatusCode);
    }

    private static async Task AddYearAsync(Browser admin, string name, string start, string end) =>
        (await admin.PostAsync("/setup/years", "/setup/years", ("New.Name", name), ("New.StartDate", start), ("New.EndDate", end))).ShouldRedirectTo("/setup/years/");
}
