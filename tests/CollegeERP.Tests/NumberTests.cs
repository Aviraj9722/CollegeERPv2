using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class NumberTests
{
    private const string Page = "/setup/number-formats";

    [Fact]
    public async Task Format_shows_a_sample_before_it_is_saved()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        Assert.Contains("20260001", await admin.ReadAsync(Page));

        await (await admin.PostAsync(Page, Page, Format("{year}{programme}{number}", save: false))).ShouldShowAsync("2026P10001");
        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.NumberSeries.CountAsync()));

        (await admin.PostAsync(Page, Page, Format("{yy}/{level}/{number}", digits: "3", start: "41"))).ShouldRedirectTo(Page);
        Assert.Contains("26/1/041", await admin.ReadAsync(Page));
    }

    [Theory]
    [InlineData("{year}{programme}", "The format must contain the running number.")]
    [InlineData("{year}{month}{number}", "{month} is not one of the parts you can use.")]
    [InlineData("{year}{number", "Every part must start with an opening brace and end with a closing brace.")]
    [InlineData("{year}{number}{number}", "Use each part only once.")]
    [InlineData("S{number}", "A number that starts again every year must contain the year.")]
    [InlineData("", "The Format field is required.")]
    public async Task Wrong_format_is_refused(string pattern, string message)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await (await admin.PostAsync(Page, Page, Format(pattern))).ShouldShowAsync(message);
        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.NumberSeries.CountAsync()));
    }

    [Fact]
    public async Task Only_administrators_set_formats()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var clerk = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        foreach (var page in new[] { Page, "/setup/subjects", "/setup/subject-groups" })
        {
            (await clerk.GetAsync(page)).ShouldRedirectTo("/access-denied");
        }
    }

    [Theory]
    [InlineData(ResetRule.AcademicYear, "2026-0001 2026-0002 2027-0001 2026-0003")]
    [InlineData(ResetRule.Never, "2026-0001 2026-0002 2027-0003 2026-0004")]
    // The clock and not the academic year decides: all four are given in the financial year 2026-27.
    [InlineData(ResetRule.FinancialYear, "2026-0001 2026-0002 2026-0003 2026-0004")]
    public async Task Numbers_start_again_as_chosen(ResetRule rule, string expected)
    {
        await using var data = await Data.CreateAsync();
        await data.SetFormatAsync("{year}-{number}", rule);
        var given = new List<string>();
        foreach (var year in new[] { data.First, data.First, data.Second, data.First })
        {
            given.Add(await data.EnrolNewAsync(year));
        }

        Assert.Equal(expected, string.Join(" ", given));
    }

    [Fact]
    public async Task New_financial_year_starts_on_the_first_of_april_in_india()
    {
        await using var data = await Data.CreateAsync();
        await data.SetFormatAsync("{year}-{number}", ResetRule.FinancialYear);
        // 31 March 23:59 and 1 April 00:00 in India.
        data.Clock.Now = new DateTimeOffset(2027, 3, 31, 18, 29, 0, TimeSpan.Zero);
        Assert.Equal("2026-0001", await data.EnrolNewAsync(data.First));
        data.Clock.Now = new DateTimeOffset(2027, 3, 31, 18, 30, 0, TimeSpan.Zero);
        Assert.Equal("2027-0001", await data.EnrolNewAsync(data.First));
    }

    [Fact]
    public async Task Changed_format_keeps_earlier_numbers_and_never_repeats_one()
    {
        await using var data = await Data.CreateAsync();
        await data.SetFormatAsync("{year}{number}", ResetRule.AcademicYear);
        Assert.Equal("20260001", await data.EnrolNewAsync(data.First));
        await data.SetFormatAsync("{year}{programme}{number}", ResetRule.AcademicYear);
        Assert.Equal("2026BA0002", await data.EnrolNewAsync(data.First));

        // Another rule counts from 1 again, so the numbers that were given already are skipped.
        await data.SetFormatAsync("{year}{number}", ResetRule.Never);
        Assert.Equal("20260002", await data.EnrolNewAsync(data.First));
        await data.SetFormatAsync("{year}{number}", ResetRule.Never, 500);
        Assert.Equal("20260500", await data.EnrolNewAsync(data.First));
        await using var db = data.Open();
        Assert.Equal(["20260001", "20260002", "20260500", "2026BA0002"], (await db.Students.Select(s => s.EnrolmentNumber!).ToListAsync()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Fifty_parallel_enrolments_get_fifty_different_numbers()
    {
        await using var data = await Data.CreateAsync();
        await data.SetFormatAsync("{year}{number}", ResetRule.AcademicYear);
        var students = new List<Guid>();
        for (var i = 0; i < 50; i++)
        {
            students.Add(await data.AddStudentAsync());
        }

        await Task.WhenAll(students.Select(student => Task.Run(() => data.EnrolAsync(student, data.First))));

        await using var db = data.Open();
        var numbers = await db.Students.Select(s => s.EnrolmentNumber).ToListAsync();
        Assert.Equal(Enumerable.Range(1, 50).Select(n => $"2026{n:0000}"), numbers.Order());
        // Each of them recorded once, however often the save was tried.
        Assert.Equal(50, await db.AuditEntries.CountAsync(e => e.Entity == nameof(Student) && e.Changes.Contains("EnrolmentNumber")));
        Assert.Equal(50, (await db.NumberCounters.SingleAsync()).LastNumber);
    }

    private static (string, string)[] Format(string pattern, string digits = "4", string start = "1", bool save = true) =>
    [
        ("Input.Pattern", pattern), ("Input.Digits", digits), ("Input.StartNumber", start), ("Input.ResetRule", "AcademicYear"),
        ("save", save ? "true" : "false")
    ];

    private sealed class FixedClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 7, 1, 6, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // One institution in a database file, so that every save can have a connection of its own as on a server.
    private sealed class Data : IAsyncDisposable
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        private readonly Guid _institution = Guid.NewGuid();
        private readonly TermPattern _pattern = new() { Name = "Annual", TermCount = 1 };
        private Level _level = null!;
        public FixedClock Clock { get; } = new();
        public AcademicYear First { get; } = new() { Name = "2026-27", StartDate = new(2026, 6, 1), EndDate = new(2027, 5, 31) };
        public AcademicYear Second { get; } = new() { Name = "2027-28", StartDate = new(2027, 6, 1), EndDate = new(2028, 5, 31) };

        public static async Task<Data> CreateAsync()
        {
            var data = new Data();
            await using var db = data.Open();
            await db.Database.EnsureCreatedAsync();
            db.Institutions.Add(new Institution { Id = data._institution, Code = "AAA", Name = "A" });
            var programme = new Programme { Name = "BA", Code = "BA", TermPatternId = data._pattern.Id };
            data._level = new Level { Name = "First year", Order = 1, ProgrammeId = programme.Id };
            db.AddRange(data._pattern, data.First, data.Second, programme, data._level);
            await db.SaveChangesAsync();
            return data;
        }

        public AppDbContext Open()
        {
            var current = new FixedInstitution(_institution);
            return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_file};Pooling=False").Options, current, current);
        }

        public async Task SetFormatAsync(string pattern, ResetRule rule, int start = 1)
        {
            await using var db = Open();
            Assert.True((await new NumberSeriesService(db, Clock).SetAsync(NumberPurpose.EnrolmentNumber,
                new NumberFormatInput { Pattern = pattern, Digits = 4, StartNumber = start, ResetRule = rule })).Succeeded);
        }

        public async Task<Guid> AddStudentAsync()
        {
            await using var db = Open();
            var student = new Student { FirstName = "Asha", Status = StudentStatus.Submitted };
            db.Add(student);
            await db.SaveChangesAsync();
            return student.Id;
        }

        public async Task EnrolAsync(Guid student, AcademicYear year)
        {
            await using var db = Open();
            var result = await new EnrolmentService(db, new NumberSeriesService(db, Clock)).EnrolAsync(student, year.Id,
                new EnrolmentInput { Place = _level.Id.ToString(), AdmissionDate = new(2026, 6, 10) });
            Assert.True(result.Succeeded, result.Error);
        }

        public async Task<string> EnrolNewAsync(AcademicYear year)
        {
            var student = await AddStudentAsync();
            await EnrolAsync(student, year);
            await using var db = Open();
            return (await db.Students.SingleAsync(s => s.Id == student)).EnrolmentNumber!;
        }

        public ValueTask DisposeAsync()
        {
            File.Delete(_file);
            return ValueTask.CompletedTask;
        }
    }
}
