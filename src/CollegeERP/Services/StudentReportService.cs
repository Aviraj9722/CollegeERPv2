using System.Globalization;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public sealed class StudentReportService(
    AppDbContext db, ICurrentInstitution institution, IInstitutionSettings settings, IAcademicYearService years, IStructureService structure,
    ISubjectService subjects, IReportFiles files, TimeProvider clock, IStringLocalizer<SharedResource> localizer) : IStudentReportService
{
    private sealed record Column(string Name, double Width, Func<Enrolment, string?> Value, bool IsNumber = false);

    public async Task<StudentReportPage?> GetAsync(StudentReport kind, StudentReportSearch search)
    {
        var switcher = await years.GetSwitcherAsync();
        var year = search.Year is null ? switcher.Viewed : switcher.Years.FirstOrDefault(y => y.Id == search.Year);
        if (year is null && search.Year is not null)
        {
            return null;
        }

        var programmes = await structure.GetProgrammesAsync();
        var allSubjects = kind == StudentReport.Subject ? await subjects.GetSubjectsAsync() : [];
        if (year is null)
        {
            return new StudentReportPage(kind, search, null, switcher.Years, programmes, [], allSubjects);
        }

        search.Year = year.Id;
        var sections = await structure.GetSectionsAsync(year.Id);
        var level = programmes.SelectMany(p => p.Levels).FirstOrDefault(l => l.Id == search.Level);
        var section = sections.FirstOrDefault(s => s.Id == search.Section);
        var subject = allSubjects.FirstOrDefault(s => s.Id == search.Subject);
        if ((search.Level is not null && level is null) || (kind == StudentReport.Subject && search.Subject is not null && subject is null) ||
            (search.Section is not null && section is null && !await db.Sections.AnyAsync(s => s.Id == search.Section)))
        {
            return null;
        }

        // A section belongs to one year, so it no longer counts after another year was chosen.
        search.Section = section?.Id;

        var words = await settings.GetWordsAsync();
        var filters = new List<ReportFilter> { new(localizer["Academic year"], year.Name) };
        if (level is not null) filters.Add(new(words[Word.Level], $"{level.Programme!.Name} – {level.Name}"));
        if (section is not null) filters.Add(new(words[Word.Section], $"{section.Level!.Name} – {section.Name}"));
        if (subject is not null) filters.Add(new(localizer["Subject"], subject.Name));
        if (kind == StudentReport.Category) filters.Add(new(localizer["Group by"], localizer.NameOf(search.By)));

        var enrolments = await FindAsync(kind, search);
        var columns = Columns(kind, words, enrolments);
        var groups = Group(kind, search, enrolments)
            .Select(g => new ReportGroup(g.Name, g.Students.Select(e => (IReadOnlyList<string>)columns.Select(c => c.Value(e) ?? "").ToList()).ToList())).ToList();
        var report = new Report(
            (await db.Institutions.SingleAsync(i => i.Id == institution.Id)).Name, localizer.NameOf(kind),
            DateOnly.FromDateTime(AuditService.ToIndia(clock.GetUtcNow().UtcDateTime)), filters,
            columns.Select(c => new ReportColumn(c.Name, c.Width, c.IsNumber)).ToList(), groups,
            // Each student once, although a student may have several subjects or reservations.
            enrolments.Select(e => e.StudentId).Distinct().Count());
        return new StudentReportPage(kind, search, report, switcher.Years, programmes, sections, allSubjects);
    }

    public async Task<byte[]?> ExportAsync(StudentReport kind, StudentReportSearch search, ExportFormat format)
    {
        if (await GetAsync(kind, search) is not { Report: { } report })
        {
            return null;
        }

        var file = await files.CreateAsync(report, format);
        db.RecordExport(nameof(StudentReport), kind.ToString(), new Dictionary<string, string?>
        {
            [nameof(ExportFormat)] = format.ToString(),
            [nameof(Student.AdmissionYearId)] = search.Year.ToString(),
            [nameof(Student.LevelId)] = search.Level?.ToString(),
            [nameof(Enrolment.SectionId)] = search.Section?.ToString(),
            [nameof(EnrolmentSubject.SubjectId)] = kind == StudentReport.Subject ? search.Subject?.ToString() : null,
            [nameof(CategoryGrouping)] = kind == StudentReport.Category ? search.By.ToString() : null
        });
        await db.SaveChangesAsync();
        return file;
    }

    // Everyone who sits in the class, also after the year has ended. Not those who left it.
    private async Task<List<Enrolment>> FindAsync(StudentReport kind, StudentReportSearch search)
    {
        var query = db.Enrolments.AsNoTracking().Include(e => e.Student).Include(e => e.Level!.Programme).Include(e => e.Section)
            .Where(e => e.AcademicYearId == search.Year && e.Outcome != EnrolmentOutcome.Left && e.Student!.Status != StudentStatus.Cancelled &&
                (search.Level == null || e.LevelId == search.Level) && (search.Section == null || e.SectionId == search.Section));
        query = kind switch
        {
            StudentReport.Subject => query.Include(e => e.Subjects).ThenInclude(s => s.Subject)
                .Where(e => search.Subject == null ? e.Subjects.Any() : e.Subjects.Any(s => s.SubjectId == search.Subject)),
            StudentReport.Reservation => query.Include(e => e.Student!.Reservations).Where(e => e.Student!.Reservations.Any()),
            _ => query
        };
        return (await query.ToListAsync())
            .OrderBy(e => e.Level!.Programme!.Name).ThenBy(e => e.Level!.Order).ThenBy(e => e.Level!.Name).ThenBy(e => e.Section?.Name)
            .ThenBy(e => e.RollNumber ?? int.MaxValue).ThenBy(e => e.Student!.FullName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private List<Column> Columns(StudentReport kind, IReadOnlyDictionary<Word, string> words, List<Enrolment> enrolments)
    {
        var columns = new List<Column>
        {
            new(words[Word.RollNumber], 0.8, e => e.RollNumber?.ToString(CultureInfo.InvariantCulture), true),
            new(words[Word.EnrolmentNumber], 1.4, e => e.Student!.EnrolmentNumber),
            new(localizer["Name"], 2.8, e => e.Student!.FullName)
        };
        if (enrolments.Any(e => e.Student!.RegionalName is not null))
        {
            columns.Add(new(localizer["Name in regional language"], 2.4, e => e.Student!.RegionalName));
        }

        // The class list already has the class above each group, and the report by gender the gender.
        if (kind != StudentReport.ClassList) columns.Add(new(words[Word.Level], 2, ClassOf));
        if (kind != StudentReport.Gender) columns.Add(new(localizer["Gender"], 1, e => GenderOf(e)));
        if (kind == StudentReport.ClassList)
        {
            columns.Add(new(localizer["Date of birth"], 1.3, e => e.Student!.DateOfBirth?.ToString("dd MMM yyyy")));
            columns.Add(new(localizer["Mobile number"], 1.4, e => e.Student!.Mobile));
        }

        if (kind == StudentReport.Category)
        {
            columns.Add(new(localizer["Category"], 1.4, e => e.Student!.Category));
            columns.Add(new(localizer["Caste"], 1.3, e => e.Student!.Caste));
            columns.Add(new(localizer["Religion"], 1.2, e => e.Student!.Religion));
        }

        return columns;
    }

    private List<(string? Name, List<Enrolment> Students)> Group(StudentReport kind, StudentReportSearch search, List<Enrolment> enrolments)
    {
        // By name, and those without a value at the end.
        List<(string?, List<Enrolment>)> By(Func<Enrolment, IEnumerable<string?>> values) => enrolments
            .SelectMany(e => values(e).Select(v => (Value: v, Enrolment: e))).GroupBy(x => x.Value)
            .OrderBy(g => g.Key is null).ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => ((string?)(g.Key ?? localizer["Not filled in"].Value), g.Select(x => x.Enrolment).ToList())).ToList();

        return kind switch
        {
            // Already in the order of the classes.
            StudentReport.ClassList => enrolments.GroupBy(e => (e.LevelId, e.SectionId)).Select(g => ((string?)ClassOf(g.First()), g.ToList())).ToList(),
            StudentReport.Subject => By(e => e.Subjects.Where(s => search.Subject == null || s.SubjectId == search.Subject)
                .Select(s => $"{s.Subject!.Name} ({s.Subject.Code})")),
            StudentReport.Reservation => By(e => e.Student!.Reservations.Select(r => r.Reservation)),
            StudentReport.Gender => By(e => [GenderOf(e)]),
            _ => By(e => [search.By switch
            {
                CategoryGrouping.Caste => e.Student!.Caste,
                CategoryGrouping.Religion => e.Student!.Religion,
                _ => e.Student!.Category
            }])
        };
    }

    private string? GenderOf(Enrolment e) => e.Student!.Gender is { } gender ? localizer.NameOf(gender) : null;

    private static string ClassOf(Enrolment e) =>
        $"{e.Level!.Programme!.Name} – {e.Level.Name}{(e.Section is null ? "" : " – " + e.Section.Name)}";
}
