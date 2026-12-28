using System.Net;
using System.Text.RegularExpressions;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class StartingSetupTests
{
    private const string Ready = "Everything needed is there. You can admit students.";

    [Fact]
    public void There_is_a_setup_for_each_kind_of_institution_and_an_empty_one()
    {
        Assert.Equal(["primary-school", "secondary-school", "junior-college", "degree-college", "training-institute", "empty"], StartingSetup.All.Select(s => s.Key));
        foreach (var setup in StartingSetup.All.Where(s => s.Key != "empty"))
        {
            Assert.Equal(Enum.GetValues<Word>().Order(), setup.Words.Keys.Order());
            Assert.Equal(Enum.GetValues<LookupList>().Where(l => l != LookupList.Caste).Order(), setup.Lists.Keys.Order());
            Assert.All(setup.Lists.Values, list => Assert.Equal(list.Count, list.Distinct(StringComparer.OrdinalIgnoreCase).Count()));
        }
    }

    [Theory]
    [InlineData("primary-school", "Primary: Nursery, Junior KG, Senior KG, Class 1, Class 2, Class 3, Class 4, Class 5", "Annual 1", "Class")]
    [InlineData("secondary-school", "Secondary: Class 6, Class 7, Class 8, Class 9, Class 10", "Annual 1", "Class")]
    [InlineData("junior-college", "Arts: Class 11, Class 12; Commerce: Class 11, Class 12; Science: Class 11, Class 12", "Annual 1", "Class")]
    [InlineData("degree-college", "BA: First Year, Second Year, Third Year; BCom: First Year, Second Year, Third Year; BSc: First Year, Second Year, Third Year", "Semester 2", "Year")]
    [InlineData("training-institute", "Certificate course: Level 1", "Annual 1", "Level")]
    public async Task Setup_and_a_year_are_enough_to_admit_a_student(string key, string programmes, string pattern, string levelWord)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await app.InstitutionAdminAsync("BBB");
        await app.SetStudentsModuleAsync("AAA", true);
        (await admin.PostAsync("/setup", "/setup/start", ("setup", key))).ShouldRedirectTo("/setup");
        Assert.Equal((programmes, pattern), await app.InInstitutionAsync("AAA", async db => (
            string.Join("; ", (await db.Programmes.Include(p => p.Levels).OrderBy(p => p.Name).ToListAsync()).Select(p => $"{p.Name}: {string.Join(", ", p.Levels.OrderBy(l => l.Order).Select(l => l.Name))}")),
            string.Join("; ", (await db.TermPatterns.ToListAsync()).Select(p => $"{p.Name} {p.TermCount}")))));
        // Exactly the last level of each programme is final.
        Assert.All(await app.InInstitutionAsync("AAA", db => db.Programmes.Include(p => p.Levels).ToListAsync()), p => Assert.Equal(p.Levels.Max(l => l.Order), p.Levels.Single(l => l.IsFinal).Order));
        Assert.Equal((0, 0, 0), await app.InInstitutionAsync("BBB", async db => (await db.Programmes.CountAsync(), await db.LookupValues.CountAsync(), await db.InstitutionLabels.CountAsync())));

        Assert.DoesNotContain(Ready, await admin.ReadAsync("/setup"));
        await admin.PostAsync("/setup/years", "/setup/years", ("New.Name", "2026-27"), ("New.StartDate", "2026-06-01"), ("New.EndDate", "2027-05-31"));
        Assert.Contains(Ready, await admin.ReadAsync("/setup"));
        Assert.Equal(int.Parse(pattern[^1..]), await app.InInstitutionAsync("AAA", db => db.Terms.CountAsync()));

        var form = await admin.ReadAsync("/students/create");
        Assert.Matches($">{levelWord}<", form);
        // A usual word is not stored, so it still follows the language of the page.
        Assert.False(await app.InInstitutionAsync("AAA", db => db.InstitutionLabels.AnyAsync(l => l.Word == Word.RollNumber)));
        Assert.Contains("<option value=\"OBC\"", form);
        var level = await app.InInstitutionAsync("AAA", db => db.Levels.OrderBy(l => l.Order).Select(l => l.Id).FirstAsync());
        await app.AdmitAsync(admin, "AAA", "Asha", ("Input.LevelId", level.ToString()));
    }

    [Fact]
    public async Task Checklist_names_what_is_missing_with_a_link()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var page = await admin.ReadAsync("/setup");
        Assert.Contains("<a href=\"/setup/years\">Add an academic year</a>", page);
        Assert.Contains("<a href=\"/setup/programmes\">Add at least one Programme with one Level</a>", page);
        Assert.Contains("Ask your platform admin to switch on the Students module", page);
        // The test school is of the type School.
        Assert.Matches("<option value=\"primary-school\" selected", page);

        await app.SetStudentsModuleAsync("AAA", true);
        await admin.PostAsync("/setup", "/setup/start", ("setup", "empty"));
        page = await admin.ReadAsync("/setup");
        Assert.Contains("Add at least one Programme with one Level</a>", page);
        Assert.DoesNotContain("Ask your platform admin", page);

        await admin.PostAsync("/setup", "/setup/start", ("setup", "secondary-school"));
        page = await admin.ReadAsync("/setup");
        Assert.DoesNotContain("Add at least one Stage with one Class</a>", page);
        Assert.Contains("Add an academic year</a>", page);

        // A closed year does not count.
        await admin.PostAsync("/setup/years", "/setup/years", ("New.Name", "2026-27"), ("New.StartDate", "2026-06-01"), ("New.EndDate", "2027-05-31"));
        Assert.Contains(Ready, await admin.ReadAsync("/setup"));
        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.Select(y => y.Id).SingleAsync());
        await admin.PostAsync($"/setup/years/{year}", $"/setup/years/{year}/close");
        Assert.Contains("Add an academic year</a>", await admin.ReadAsync("/setup"));
    }

    [Fact]
    public async Task Setup_only_adds_what_is_missing_and_is_refused_once_there_are_students()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.PostAsync("/setup/words", "/setup/words", ("words[Level]", "Standard"));
        await admin.PostAsync("/setup/lists/Category", "/setup/lists/Category", ("New.Values", "obc"));
        await admin.PostAsync("/setup", "/setup/start", ("setup", "secondary-school"));
        await admin.PostAsync("/setup", "/setup/start", ("setup", "secondary-school"));
        Assert.Equal(("Primary, Secondary", "obc, General, EWS, SC, ST", "Standard", 1, 1), await app.InInstitutionAsync("AAA", async db => (
            string.Join(", ", await db.Programmes.OrderBy(p => p.Name).Select(p => p.Name).ToListAsync()),
            string.Join(", ", await db.LookupValues.Where(v => v.List == LookupList.Category).OrderBy(v => v.Order).Select(v => v.Value).ToListAsync()),
            await db.InstitutionLabels.Where(l => l.Word == Word.Level).Select(l => l.Text).SingleAsync(),
            await db.TermPatterns.CountAsync(), await db.Terms.CountAsync())));

        var level = await app.InInstitutionAsync("AAA", db => db.Levels.Where(l => l.Name == "Class 6").Select(l => l.Id).SingleAsync());
        await app.AdmitAsync(admin, "AAA", "Asha", ("Input.LevelId", level.ToString()));
        Assert.DoesNotContain("Use this setup", await admin.ReadAsync("/setup"));
        await admin.PostAsync("/setup", "/setup/start", ("setup", "degree-college"));
        Assert.Contains("There are already students, so a starting setup can no longer be used.", await admin.ReadAsync("/setup"));
        Assert.Equal(2, await app.InInstitutionAsync("AAA", db => db.Programmes.CountAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/setup", "/setup/start", ("setup", "other"))).StatusCode);
    }

    [Fact]
    public void Type_of_an_institution_is_used_only_to_suggest_a_starting_setup()
    {
        var project = TranslationFileTests.Project;
        // These store, choose or show the type. Only the starting setups act on it.
        string[] allowed =
        [
            "Data/AuditTrail.cs", "Models/Institution.cs", "Models/InstitutionInputs.cs", "Models/StartingSetup.cs", "Controllers/InstitutionsController.cs",
            "Services/InstitutionService.cs", "Services/StartingSetupService.cs", "Views/Institutions/Create.cshtml", "Views/Institutions/Edit.cshtml",
            "Views/Institutions/Index.cshtml", "Views/Shared/History.cshtml"
        ];
        var files = new[] { "Controllers", "Data", "Models", "Services", "Views" }.SelectMany(f => Directory.EnumerateFiles(Path.Combine(project, f), "*.cs*", SearchOption.AllDirectories))
            .Select(f => (Name: Path.GetRelativePath(project, f).Replace('\\', '/'), Text: File.ReadAllText(f))).Where(f => !f.Name.StartsWith("Data/Migrations/")).ToList();
        var found = files.Where(f => Regex.IsMatch(f.Text, @"\bInstitutionType\b|\b(institution|Institution|i|item)!?\.Type\b")).Select(f => f.Name).ToList();
        Assert.Equal(allowed.Order(), found.Order());

        // And none of them decides anything by it, apart from that suggestion.
        var decisions = files.Where(f => allowed.Contains(f.Name)).SelectMany(f => f.Text.Split('\n').Where(l => Regex.IsMatch(l, @"(==|!=|\bis\b|switch).*\bType\b|\bType\b\s*(==|!=|is\b|switch)|InstitutionType\.\w"))
            .Select(l => f.Name + ": " + l.Trim())).ToList();
        Assert.Equal(["Services/StartingSetupService.cs"], decisions.Select(d => d.Split(':')[0]).Distinct());
    }
}
