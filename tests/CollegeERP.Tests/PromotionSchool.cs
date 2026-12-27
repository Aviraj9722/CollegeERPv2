using System.Linq.Expressions;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

// The institution AAA with Class 1 and the final Class 2, both with the sections A and B, in 2026-27 and 2027-28.
public sealed class PromotionSchool(TestApp app, Browser admin)
{
    private readonly Dictionary<string, Guid> _years = [], _levels = [];
    private int _students;
    public Browser Admin => admin;

    public static async Task<PromotionSchool> CreateAsync(TestApp app, bool nextYear = true)
    {
        var school = new PromotionSchool(app, await app.SchoolAsync("AAA"));
        await app.InInstitutionAsync("AAA", async db =>
        {
            var programme = await db.Programmes.Include(p => p.Levels).SingleAsync();
            db.Add(new Level { Name = "Class 2", Order = 2, IsFinal = true, ProgrammeId = programme.Id });
            if (nextYear)
            {
                db.Add(new AcademicYear { Name = "2027-28", StartDate = new(2027, 6, 1), EndDate = new(2028, 5, 31) });
            }

            await db.SaveChangesAsync();
            foreach (var year in await db.AcademicYears.ToListAsync())
            {
                school._years[year.Name] = year.Id;
                foreach (var level in await db.Levels.ToListAsync())
                {
                    school._levels[level.Name] = level.Id;
                    db.AddRange(new[] { "A", "B" }.Select(name => new Section { Name = name, AcademicYearId = year.Id, LevelId = level.Id }));
                }
            }

            return await db.SaveChangesAsync();
        });
        return school;
    }

    public Task<Guid> YearAsync(string name) => Task.FromResult(_years[name]);
    public Task<Guid> LevelAsync(string name) => Task.FromResult(_levels[name]);

    // Enrolled in 2026-27 as Student01, Student02 and so on. Returns the enrolments.
    public Task<List<Guid>> AddStudentsAsync(int count, string? section, string level = "Class 1", bool roll = false) => app.InInstitutionAsync("AAA", async db =>
    {
        var sectionId = section is null ? null : (Guid?)await SectionAsync("2026-27", level, section);
        var programme = await db.Programmes.Select(p => p.Id).FirstAsync();
        var enrolments = new List<Guid>();
        for (var i = 1; i <= count; i++)
        {
            var student = new Student
            {
                FirstName = $"Student{++_students:00}", EnrolmentNumber = $"N{_students}", Status = StudentStatus.Submitted,
                AdmissionYearId = _years["2026-27"], LevelId = _levels[level]
            };
            var enrolment = new Enrolment
            {
                StudentId = student.Id, AcademicYearId = _years["2026-27"], ProgrammeId = programme, LevelId = _levels[level], SectionId = sectionId,
                RollNumber = roll ? i : null, AdmissionDate = new(2026, 6, 10)
            };
            db.AddRange(student, enrolment);
            enrolments.Add(enrolment.Id);
        }

        await db.SaveChangesAsync();
        return enrolments;
    });

    public Task<Guid> SectionAsync(string year, string level, string name, int? capacity = null) => app.InInstitutionAsync("AAA", async db =>
    {
        var (yearId, levelId) = (_years[year], _levels[level]);
        if (await db.Sections.FirstOrDefaultAsync(s => s.AcademicYearId == yearId && s.LevelId == levelId && s.Name == name) is not { } section)
        {
            db.Add(section = new Section { AcademicYearId = yearId, LevelId = levelId, Name = name, Capacity = capacity });
            await db.SaveChangesAsync();
        }

        return section.Id;
    });

    public string Promote(string level = "Class 1", Guid? section = null, string from = "2026-27") =>
        $"/students/promotions/create?from={_years[from]}&level={_levels[level]}" + (section is null ? "" : $"&section={section}");

    // Students of a section go to the section with the same name, unless the fields say something else.
    public async Task<HttpResponseMessage> PromoteAsync(Dictionary<Guid, string> outcomes, string level = "Class 1", Guid? section = null,
        (string Name, string Value)[]? more = null, string from = "2026-27", string to = "2027-28", string? formPage = null)
    {
        var page = Promote(level, section, from);
        var fields = outcomes.Select(o => ($"Input.Outcomes[{o.Key}]", o.Value)).ToList();
        if (_years.TryGetValue(to, out var toId) || (toId = await FindYearAsync(to)) != Guid.Empty)
        {
            fields.Add(("Input.ToYearId", toId.ToString()));
            if (level == "Class 1" && more?.Any(m => m.Name.StartsWith("Input.Sections")) != true)
            {
                foreach (var name in new[] { "A", "B" })
                {
                    fields.Add(($"Input.Sections[{await SectionAsync(from, level, name)}]", (await SectionAsync(to, "Class 2", name)).ToString()));
                }
            }
        }

        return await admin.PostAsync(formPage ?? "/students/promotions", page, [.. fields, .. more ?? []]);
    }

    public async Task UndoAsync()
    {
        var batch = await app.InInstitutionAsync("AAA", db => db.PromotionBatches.OrderByDescending(b => b.MadeUtc).Select(b => b.Id).FirstAsync());
        (await admin.PostAsync("/students/promotions", $"/students/promotions/{batch}/undo")).ShouldRedirectTo("/students/promotions");
    }

    public Task CloseAsync(string year) => admin.PostAsync($"/setup/years/{_years[year]}", $"/setup/years/{_years[year]}/close");

    public Task<int> CountAsync(Expression<Func<Enrolment, bool>> filter) => app.InInstitutionAsync("AAA", db => db.Enrolments.CountAsync(filter));

    public Task<Guid> StudentAsync(string name) => app.InInstitutionAsync("AAA", db => db.Students.Where(s => s.FirstName == name).Select(s => s.Id).SingleAsync());

    // For example "Student01 Class 1 A 5".
    public async Task<List<string>> PlacesAsync(string year) => (await app.InInstitutionAsync("AAA", db => db.Enrolments.Where(e => e.AcademicYear!.Name == year)
            .Select(e => new { e.Student!.FirstName, Level = e.Level!.Name, Section = e.Section!.Name, e.RollNumber }).ToListAsync()))
        .Select(e => $"{e.FirstName} {e.Level} {e.Section} {e.RollNumber?.ToString() ?? "-"}").Order().ToList();

    // For example "Student01 Left 2027-05-31 Moved".
    public async Task<List<string>> StatusesAsync() => (await app.InInstitutionAsync("AAA", db => db.Students.OrderBy(s => s.FirstName).ToListAsync()))
        .Select(s => $"{s.FirstName} {s.Status} {s.LeavingDate:yyyy-MM-dd} {s.LeavingReason}").ToList();

    private Task<Guid> FindYearAsync(string name) => app.InInstitutionAsync("AAA", db => db.AcademicYears.Where(y => y.Name == name).Select(y => y.Id).SingleOrDefaultAsync());
}
