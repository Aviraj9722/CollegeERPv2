using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using static CollegeERP.Tests.EnrolmentSteps;

namespace CollegeERP.Tests;

public sealed class ClassTests
{
    private const string Classes = "/students/classes";

    [Fact]
    public async Task Roll_numbers_follow_three_orders_can_be_swapped_and_are_never_double()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var place = await AddSectionAsync(app, admin, "A");
        var page = $"{Classes}/{await YearAsync(app, "AAA")}/{place}";
        foreach (var (name, date) in new[] { ("Chitra", "2026-06-11"), ("asha", "2026-06-12"), ("Bharat", "2026-06-10") })
        {
            await EnrolAsync(app, admin, "AAA", await app.AdmitAsync(admin, "AAA", name), place, date: date);
        }

        Assert.Equal("asha - Bharat - Chitra -", await RollsAsync(app));
        foreach (var (order, expected) in new[]
        {
            ("Name", "asha 1 Bharat 2 Chitra 3"), ("AdmissionDate", "asha 3 Bharat 1 Chitra 2"), ("EnrolmentNumber", "asha 2 Bharat 3 Chitra 1")
        })
        {
            (await admin.PostAsync(page, page + "/assign-roll-numbers", ("order", order))).ShouldRedirectTo(page);
            Assert.Equal(expected, await RollsAsync(app));
        }

        var ids = await app.InInstitutionAsync("AAA", db => db.Enrolments.Include(e => e.Student).ToDictionaryAsync(e => e.Student!.FirstName, e => $"rolls[{e.Id}]"));
        (await admin.PostAsync(page, page + "/roll-numbers", (ids["asha"], "3"), (ids["Bharat"], "2"))).ShouldRedirectTo(page);
        Assert.Equal("asha 3 Bharat 2 Chitra 1", await RollsAsync(app));

        // Refused with a message, and what was typed stays on the page.
        foreach (var (typed, message) in new[]
        {
            ("1", "The roll number 1 is already used in this class."), ("0", "0 is not a possible roll number."), ("12a", "12a is not a possible roll number."),
            ("99999999999", "99999999999 is not a possible roll number.")
        })
        {
            var response = await admin.PostAsync(page, page + "/roll-numbers", (ids["asha"], typed));
            await response.ShouldShowAsync(message);
            await response.ShouldShowAsync($"value=\"{typed}\"");
        }

        var fourth = await app.AdmitAsync(admin, "AAA", "Dev");
        await (await EnrolAsync(app, admin, "AAA", fourth, place, more: [("Input.RollNumber", "3")])).ShouldShowAsync("The roll number 3 is already used in this class.");
        Assert.Equal("asha 3 Bharat 2 Chitra 1", await RollsAsync(app));

        // The same number in another section is fine, and a cancelled admission frees its number.
        (await EnrolAsync(app, admin, "AAA", fourth, await AddSectionAsync(app, admin, "B"), more: [("Input.RollNumber", "3")])).ShouldRedirectTo("/students/");
        var asha = await StudentIdAsync(app, "asha");
        await admin.PostAsync($"/students/{asha}", $"/students/{asha}/cancel", ("reason", "Moved away"));
        await admin.ReadAsync("/");
        Assert.DoesNotContain("asha", await admin.ReadAsync(page));
        (await admin.PostAsync(page, page + "/roll-numbers", (ids["Bharat"], "3"))).ShouldRedirectTo(page);
    }

    [Fact]
    public async Task Class_gets_compulsory_subjects_and_a_student_chooses_within_the_limits()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var place = await AddSectionAsync(app, admin, "A");
        var page = $"{Classes}/{await YearAsync(app, "AAA")}/{place}";
        var subjects = await AddSubjectsAsync(app, admin, "English", "Marathi", "Maths", "Art", "Music", "Dance", "Drama");
        (await AddGroupAsync(app, admin, "General", 1, 1, subjects[..3], subjects[3..])).ShouldRedirectTo("/setup/subject-groups");
        foreach (var name in new[] { "Asha", "Ravi" })
        {
            await EnrolAsync(app, admin, "AAA", await app.AdmitAsync(admin, "AAA", name), place);
        }

        var group = await app.InInstitutionAsync("AAA", db => db.SubjectGroups.Select(g => g.Id).SingleAsync());
        (await admin.PostAsync(page, page + "/subjects", ("groupId", group.ToString()))).ShouldRedirectTo(page);
        Assert.Equal("English, Marathi, Maths", await SubjectsAsync(app, "Asha"));
        Assert.Equal("English, Marathi, Maths", await SubjectsAsync(app, "Ravi"));
        Assert.Contains("Optional subjects missing", await admin.ReadAsync(page));

        var id = await EnrolmentIdAsync(app, await StudentIdAsync(app, "Asha"));
        var url = $"/students/enrolments/{id}";
        Task<HttpResponseMessage> ChooseAsync(params Guid[] optional) =>
            admin.PostAsync(url, url + "/subjects", [("groupId", group.ToString()), .. optional.Select(o => ($"optional[{group}]", o.ToString()))]);
        foreach (var (chosen, message) in new (Guid[], string)[]
        {
            ([], "General: choose exactly 1 optional subjects. You chose 0."), ([subjects[3], subjects[4]], "General: choose exactly 1 optional subjects. You chose 2."),
            ([subjects[0]], "Choose values from the lists.")
        })
        {
            (await ChooseAsync(chosen)).ShouldRedirectTo(url);
            Assert.Contains(message, await admin.ReadAsync(url));
            Assert.Equal("English, Marathi, Maths", await SubjectsAsync(app, "Asha"));
        }

        await ChooseAsync(subjects[3]);
        Assert.Equal("Art, English, Marathi, Maths", await SubjectsAsync(app, "Asha"));
        // Applying the group again keeps the choice.
        await admin.PostAsync(page, page + "/subjects", ("groupId", group.ToString()));
        Assert.Equal("Art, English, Marathi, Maths", await SubjectsAsync(app, "Asha"));
        await ChooseAsync(subjects[4]);
        Assert.Equal("English, Marathi, Maths, Music", await SubjectsAsync(app, "Asha"));
        Assert.Contains("Music", await admin.ReadAsync($"/students/{await StudentIdAsync(app, "Asha")}/history"));

        // What is in use stays.
        await admin.PostAsync("/setup/subjects", $"/setup/subjects/{subjects[4]}/delete");
        Assert.Contains("Music is in use", await admin.ReadAsync("/setup/subjects"));
        await admin.PostAsync($"/setup/subject-groups/{group}", $"/setup/subject-groups/{group}/delete");
        Assert.Contains("General is in use", await admin.ReadAsync($"/setup/subject-groups/{group}"));
        Assert.Equal((7, 1), await app.InInstitutionAsync("AAA", async db => (await db.Subjects.CountAsync(), await db.SubjectGroups.CountAsync())));
    }

    [Fact]
    public async Task Subject_group_checks_its_limits_and_choices()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var subjects = await AddSubjectsAsync(app, admin, "English", "Art", "Music");
        await (await admin.PostAsync("/setup/subjects", "/setup/subjects", ("New.Name", "Drawing"), ("New.Code", "s1"), ("New.Kind", "Theory")))
            .ShouldShowAsync("The code s1 is already taken.");

        const string limits = "Check the limits:";
        await (await AddGroupAsync(app, admin, "General", 0, 0, [], [])).ShouldShowAsync("Choose at least one subject.");
        await (await AddGroupAsync(app, admin, "General", 2, 1, subjects[..1], subjects[1..])).ShouldShowAsync(limits);
        await (await AddGroupAsync(app, admin, "General", 0, 3, subjects[..1], subjects[1..])).ShouldShowAsync(limits);
        await (await AddGroupAsync(app, admin, "General", 0, 0, [Guid.NewGuid()], [])).ShouldShowAsync("Choose values from the lists.");
        await admin.PostAsync("/setup/subjects", $"/setup/subjects/{subjects[2]}/status", ("active", "false"));
        await (await AddGroupAsync(app, admin, "General", 0, 1, subjects[..1], subjects[2..])).ShouldShowAsync("Choose values from the lists.");

        (await AddGroupAsync(app, admin, "General", 0, 1, subjects[..1], subjects[1..2])).ShouldRedirectTo("/setup/subject-groups");
        await (await AddGroupAsync(app, admin, "general", 0, 0, subjects[..1], [])).ShouldShowAsync("general already exists.");

        // Editing replaces the subjects. Nobody has the group yet, so it can also be deleted.
        var url = "/setup/subject-groups/" + await app.InInstitutionAsync("AAA", db => db.SubjectGroups.Select(g => g.Id).SingleAsync());
        (await admin.PostAsync(url, url, ("Input.Name", "Arts"), ("Input.ChooseMin", "0"), ("Input.ChooseMax", "0"), ($"Input.Subjects[{subjects[1]}]", "Compulsory")))
            .ShouldRedirectTo("/setup/subject-groups");
        Assert.Equal((subjects[1], true), await app.InInstitutionAsync("AAA", async db => await db.SubjectGroupItems.SingleAsync() is var i ? (i.SubjectId, i.IsCompulsory) : default));
        await admin.PostAsync(url, url + "/delete");
        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.SubjectGroups.CountAsync()));
    }

    [Fact]
    public async Task Students_are_found_by_number_and_section_and_copied_without_the_number()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var a = await AddSectionAsync(app, admin, "A");
        var b = await AddSectionAsync(app, admin, "B");
        var asha = await app.AdmitAsync(admin, "AAA", "Asha");
        var ravi = await app.AdmitAsync(admin, "AAA", "Ravi");
        await app.AdmitAsync(admin, "AAA", "Waiting");
        await EnrolAsync(app, admin, "AAA", asha, a);
        await EnrolAsync(app, admin, "AAA", ravi, b);
        await admin.ReadAsync("/");

        async Task<string> FoundAsync(string query)
        {
            var html = await admin.ReadAsync("/students" + query);
            return string.Join(" ", new[] { "Asha", "Ravi", "Waiting" }.Where(html.Contains));
        }

        Assert.Equal("Asha Ravi Waiting", await FoundAsync(""));
        Assert.Equal("Asha", await FoundAsync("?q=20260001"));
        Assert.Equal("Asha", await FoundAsync("?section=" + a.Split('_')[1]));
        Assert.Equal("Ravi", await FoundAsync("?section=" + b.Split('_')[1]));
        Assert.Equal("Asha Ravi Waiting", await FoundAsync("?level=" + a.Split('_')[0]));
        // Next year only the student who is enrolled there is listed.
        await AddYearAsync(admin);
        await EnrolAsync(app, admin, "AAA", ravi, a.Split('_')[0], "2027-28");
        await admin.ReadAsync("/");
        Assert.Equal("Ravi", await FoundAsync("?year=" + await YearAsync(app, "AAA", "2027-28")));

        Assert.Contains("value=\"Asha\"", await admin.ReadAsync($"/students/create?copyFrom={asha}"));
        var copy = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.ConfirmDuplicate", "true"));
        Assert.Null(await NumberAsync(app, copy));
        Assert.Equal("20260001", await NumberAsync(app, asha));
    }

    [Fact]
    public async Task Classes_need_the_students_module_like_other_student_pages()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = $"{Classes}/{await YearAsync(app, "AAA")}/{await PlaceAsync(app, "AAA")}";
        var clerk = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        foreach (var url in new[] { Classes, page })
        {
            Assert.NotEqual(HttpStatusCode.OK, (await app.NewBrowser().GetAsync(url)).StatusCode);
            Assert.NotEqual(HttpStatusCode.OK, (await clerk.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(url)).StatusCode);
        }

        await app.SetStudentsModuleAsync("AAA", false);
        Assert.NotEqual(HttpStatusCode.OK, (await admin.GetAsync(Classes)).StatusCode);
    }
}
