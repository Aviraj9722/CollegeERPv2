using System.Net;
using Microsoft.EntityFrameworkCore;
using static CollegeERP.Tests.EnrolmentSteps;

namespace CollegeERP.Tests;

public sealed class YearCopyTests
{
    [Fact]
    public async Task New_year_gets_the_sections_and_groups_and_later_changes_stay_apart()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await AddSectionAsync(app, admin, "A", "40");
        await AddSectionAsync(app, admin, "B");
        var subjects = await AddSubjectsAsync(app, admin, "English", "Hindi", "Art", "Music");
        await AddGroupAsync(app, admin, "General", 1, 2, subjects[..2], subjects[2..]);
        await AddYearAsync(admin);
        var (old, next) = (await YearAsync(app, "AAA"), await YearAsync(app, "AAA", "2027-28"));
        var before = await StateAsync(app, old);
        Assert.Equal("A40 B|General 1-2: Art, English*, Hindi*, Music", before);

        // Section B is there already, and stays as it is.
        await admin.PostAsync("/setup/sections", $"/setup/years/{next}/sections", ("New.LevelId", await PlaceAsync(app, "AAA")), ("New.Name", "b"), ("New.Capacity", "10"));
        var page = $"/setup/years/{next}";
        (await admin.PostAsync(page, page + "/copy", ("from", old.ToString()))).ShouldRedirectTo(page);
        Assert.Contains("Copied from 2026-27. Section: 1. Subject groups: 1.", await admin.ReadAsync(page));
        Assert.Equal("A40 b10|General 1-2: Art, English*, Hindi*, Music", await StateAsync(app, next));

        // Again: nothing twice.
        await admin.PostAsync(page, page + "/copy", ("from", old.ToString()));
        Assert.Contains("Section: 0. Subject groups: 0.", await admin.ReadAsync(page));

        // Changes in the new year.
        var (section, group) = await app.InInstitutionAsync("AAA", async db => (await db.Sections.Where(s => s.AcademicYearId == next && s.Name == "A").Select(s => s.Id).SingleAsync(),
            await db.SubjectGroups.Where(g => g.AcademicYearId == next).Select(g => g.Id).SingleAsync()));
        await admin.PostAsync("/setup/sections", $"/setup/sections/{section}/delete");
        await admin.PostAsync($"/setup/subject-groups/{group}", $"/setup/subject-groups/{group}",
            ("Input.Name", "Changed"), ("Input.ChooseMin", "0"), ("Input.ChooseMax", "0"), ($"Input.Subjects[{subjects[0]}]", "Compulsory"));
        Assert.Equal("b10|Changed 0-0: English*", await StateAsync(app, next));
        Assert.Equal(before, await StateAsync(app, old));
    }

    [Fact]
    public async Task What_is_no_longer_used_is_not_copied()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var subjects = await AddSubjectsAsync(app, admin, "English", "Art", "Music");
        await AddGroupAsync(app, admin, "General", 2, 2, subjects[..1], subjects[1..]);
        await AddGroupAsync(app, admin, "Only music", 0, 0, subjects[2..], []);
        await admin.PostAsync("/setup/subjects", $"/setup/subjects/{subjects[2]}/status", ("active", "false"));
        await AddYearAsync(admin);
        var (old, next) = (await YearAsync(app, "AAA"), await YearAsync(app, "AAA", "2027-28"));
        await admin.PostAsync($"/setup/years/{next}", $"/setup/years/{next}/copy", ("from", old.ToString()));
        Assert.Equal("|General 1-1: Art, English*", await StateAsync(app, next));
    }

    [Fact]
    public async Task Closed_year_and_years_of_others_are_refused()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await app.SchoolAsync("BBB");
        await AddSectionAsync(app, admin, "A");
        await AddYearAsync(admin);
        var (old, next, foreign) = (await YearAsync(app, "AAA"), await YearAsync(app, "AAA", "2027-28"), await YearAsync(app, "BBB"));
        var page = $"/setup/years/{next}";
        foreach (var from in new[] { foreign, next, Guid.NewGuid() })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync(page, page + "/copy", ("from", from.ToString()))).StatusCode);
        }

        await admin.PostAsync(page, page + "/close");
        await admin.PostAsync(page, page + "/copy", ("from", old.ToString()));
        Assert.Contains("The academic year 2027-28 is closed.", await admin.ReadAsync(page));
        Assert.Equal("|", await StateAsync(app, next));
    }

    private static Task<string> StateAsync(TestApp app, Guid year) => app.InInstitutionAsync("AAA", async db =>
    {
        var sections = await db.Sections.Where(s => s.AcademicYearId == year).ToListAsync();
        var groups = await db.SubjectGroups.Include(g => g.Items).ThenInclude(i => i.Subject).Where(g => g.AcademicYearId == year).ToListAsync();
        return string.Join(" ", sections.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => s.Name + s.Capacity)) + "|" + string.Join("; ", groups.OrderBy(g => g.Name)
            .Select(g => $"{g.Name} {g.ChooseMin}-{g.ChooseMax}: {string.Join(", ", g.Items.OrderBy(i => i.Subject!.Name).Select(i => i.Subject!.Name + (i.IsCompulsory ? "*" : "")))}"));
    });
}
