using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using static CollegeERP.Tests.EnrolmentSteps;

namespace CollegeERP.Tests;

public sealed class EnrolmentTests
{
    [Fact]
    public async Task Enrolment_gives_a_permanent_number_that_the_second_year_keeps()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var place = await PlaceAsync(app, "AAA");
        var id = await app.AdmitAsync(admin, "AAA", "Asha");
        Assert.Null(await NumberAsync(app, id));

        (await EnrolAsync(app, admin, "AAA", id, place, more: [("Input.RollNumber", "7"), ("Input.FormNumber", "F-12")])).ShouldRedirectTo($"/students/{id}");
        Assert.Equal("20260001", await NumberAsync(app, id));
        var page = await admin.ReadAsync($"/students/{id}");
        Assert.Contains("Asha was enrolled with the number 20260001.", page);

        await (await EnrolAsync(app, admin, "AAA", id, place)).ShouldShowAsync("This student is already enrolled in Primary for 2026-27.");

        await AddYearAsync(admin);
        (await EnrolAsync(app, admin, "AAA", id, place, "2027-28")).ShouldRedirectTo($"/students/{id}");
        Assert.Equal("20260001", await NumberAsync(app, id));
        page = await admin.ReadAsync($"/students/{id}");
        Assert.True(page.LastIndexOf("2027-28", StringComparison.Ordinal) < page.LastIndexOf("2026-27", StringComparison.Ordinal), "The newest year comes first.");

        var history = await admin.ReadAsync($"/students/{id}/history");
        Assert.All(["20260001", "F-12", "Primary", "Class 1"], text => Assert.Contains(text, history));
    }

    [Fact]
    public async Task Draft_cancelled_admission_and_closed_year_cannot_be_enrolled()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var place = await PlaceAsync(app, "AAA");
        var draft = (await admin.PostAsync("/students/create", "/students/create", ("Input.FirstName", "Ravi"))).Headers.Location!.OriginalString.Split('/')[2];
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/students/{draft}/enrol")).StatusCode);
        var id = await app.AdmitAsync(admin, "AAA", "Asha");
        await (await EnrolAsync(app, admin, "AAA", draft, place, formPage: $"/students/{id}/enrol")).ShouldShowAsync("Submit the admission first.");

        await AddYearAsync(admin);
        var year = await YearAsync(app, "AAA");
        await admin.PostAsync($"/setup/years/{year}", $"/setup/years/{year}/close");
        await (await EnrolAsync(app, admin, "AAA", id, place)).ShouldShowAsync("The academic year 2026-27 is closed.");

        await admin.PostAsync($"/setup/years/{year}", $"/setup/years/{year}/reopen", ("Reason", "Late admission"));
        await admin.PostAsync($"/students/{id}", $"/students/{id}/cancel", ("reason", "Moved away"));
        Assert.Equal(HttpStatusCode.NotFound, (await EnrolAsync(app, admin, "AAA", id, place, formPage: "/students/create")).StatusCode);
        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.Enrolments.CountAsync()));
    }

    [Fact]
    public async Task Full_section_asks_first()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var place = await AddSectionAsync(app, admin, "A", "1");
        var first = await app.AdmitAsync(admin, "AAA", "Asha");
        var second = await app.AdmitAsync(admin, "AAA", "Ravi");
        (await EnrolAsync(app, admin, "AAA", first, place)).ShouldRedirectTo("/students/");

        var response = await EnrolAsync(app, admin, "AAA", second, place);
        await response.ShouldShowAsync("Class 1 A is full: it has 1 students and a capacity of 1.");
        await response.ShouldShowAsync("Place the student here anyway.");
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.Enrolments.CountAsync()));

        (await EnrolAsync(app, admin, "AAA", second, place, more: [("Input.ConfirmFull", "true")])).ShouldRedirectTo("/students/");
        // A student who is already there is not asked again.
        var enrolment = await EnrolmentIdAsync(app, second);
        (await admin.PostAsync($"/students/enrolments/{enrolment}", $"/students/enrolments/{enrolment}",
            ("Input.Place", place), ("Input.AdmissionDate", "2026-06-10"))).ShouldRedirectTo("/students/enrolments/");
    }

    [Fact]
    public async Task Moving_clears_the_roll_number_and_another_level_clears_the_subjects()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var a = await AddSectionAsync(app, admin, "A");
        var b = await AddSectionAsync(app, admin, "B");
        var subjects = await AddSubjectsAsync(app, admin, "English");
        await AddGroupAsync(app, admin, "General", 0, 0, subjects, []);
        var group = await app.InInstitutionAsync("AAA", db => db.SubjectGroups.Select(g => g.Id).SingleAsync());
        var student = await app.AdmitAsync(admin, "AAA", "Asha");
        await EnrolAsync(app, admin, "AAA", student, a, more: [("Input.RollNumber", "5")]);
        var url = $"/students/enrolments/{await EnrolmentIdAsync(app, student)}";
        await admin.PostAsync(url, url + "/subjects", ("groupId", group.ToString()));

        Task<HttpResponseMessage> MoveAsync(string place, string roll) =>
            admin.PostAsync(url, url, ("Input.Place", place), ("Input.AdmissionDate", "2026-06-10"), ("Input.RollNumber", roll));
        (await MoveAsync(b, "5")).ShouldRedirectTo(url);
        Assert.Equal("Asha -", await RollsAsync(app));
        Assert.Equal("English", await SubjectsAsync(app, "Asha"));
        (await MoveAsync(a, "9")).ShouldRedirectTo(url);
        Assert.Equal("Asha 9", await RollsAsync(app));

        var programme = await app.InInstitutionAsync("AAA", db => db.Programmes.Select(p => p.Id).SingleAsync());
        await admin.PostAsync($"/setup/programmes/{programme}", $"/setup/programmes/{programme}/levels", ("NewLevel.Name", "Class 2"), ("NewLevel.Order", "2"));
        var next = await app.InInstitutionAsync("AAA", db => db.Levels.Where(l => l.Name == "Class 2").Select(l => l.Id).SingleAsync());
        (await MoveAsync(next.ToString(), "9")).ShouldRedirectTo(url);
        Assert.Equal("Asha -", await RollsAsync(app));
        Assert.Equal("", await SubjectsAsync(app, "Asha"));
        Assert.Equal("20260001", await NumberAsync(app, student));

        var history = await admin.ReadAsync($"/students/{student}/history");
        Assert.All(["Class 2", "English", "General"], text => Assert.Contains(text, history));

        // A class that is in use cannot be deleted.
        await admin.PostAsync($"/setup/levels/{next}", $"/setup/levels/{next}/delete");
        Assert.True(await app.InInstitutionAsync("AAA", db => db.Levels.AnyAsync(l => l.Id == next)));
    }

    [Fact]
    public async Task Enrolments_of_another_institution_are_not_found()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var stranger = await app.SchoolAsync("BBB");
        var place = await AddSectionAsync(app, admin, "A");
        var subjects = await AddSubjectsAsync(app, admin, "English");
        await AddGroupAsync(app, admin, "General", 0, 0, subjects, []);
        var group = await app.InInstitutionAsync("AAA", db => db.SubjectGroups.Select(g => g.Id).SingleAsync());
        var student = await app.AdmitAsync(admin, "AAA", "Asha");
        await EnrolAsync(app, admin, "AAA", student, place);
        var enrolment = await EnrolmentIdAsync(app, student);
        var year = await YearAsync(app, "AAA");
        var before = await app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync());

        foreach (var url in new[]
        {
            $"/students/{student}/enrol", $"/students/enrolments/{enrolment}", $"/students/classes/{year}/{place}", $"/setup/subject-groups/{group}",
            $"/setup/years/{year}/subject-groups/create"
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        }

        (string, string)[] input = [("Input.Place", place), ("Input.AdmissionDate", "2026-06-10"), ("Input.Name", "X"), ("Input.ChooseMin", "0"), ("Input.ChooseMax", "0"),
            ("Input.LevelId", place.Split('_')[0]), ("groupId", group.ToString()), ("order", "Name"), ("active", "false"), ($"rolls[{enrolment}]", "4")];
        foreach (var url in new[]
        {
            $"/students/{student}/enrol?year={year}", $"/students/enrolments/{enrolment}", $"/students/enrolments/{enrolment}/subjects",
            $"/students/classes/{year}/{place}/roll-numbers", $"/students/classes/{year}/{place}/assign-roll-numbers", $"/students/classes/{year}/{place}/subjects",
            $"/setup/subject-groups/{group}", $"/setup/subject-groups/{group}/delete", $"/setup/years/{year}/subject-groups/create",
            $"/setup/subjects/{subjects[0]}/status", $"/setup/subjects/{subjects[0]}/delete"
        })
        {
            Assert.Equal((url, HttpStatusCode.NotFound), (url, (await stranger.PostAsync("/setup/subjects", url, input)).StatusCode));
        }

        // Its own student, but a class of the other institution.
        var own = await app.AdmitAsync(stranger, "BBB", "Usha");
        await (await EnrolAsync(app, stranger, "BBB", own, place)).ShouldShowAsync("Choose values from the lists.");
        Assert.Equal(before, await app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync()));

        // Each institution counts for itself.
        await EnrolAsync(app, stranger, "BBB", own, await PlaceAsync(app, "BBB"));
        Assert.Equal("20260001", await NumberAsync(app, own, "BBB"));
    }
}
