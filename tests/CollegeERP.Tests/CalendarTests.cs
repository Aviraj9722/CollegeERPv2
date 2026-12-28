using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class CalendarTests
{
    [Fact]
    public async Task Lookup_knows_the_week_the_holidays_and_the_extra_working_days()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await app.SchoolAsync("BBB");
        var page = await PageAsync(app);
        // 15 August 2026 is a Saturday, and 16 August a Sunday.
        Assert.Equal(new DayStatus(true, null), await DayAsync(app, "2026-08-15"));
        Assert.Equal(new DayStatus(false, null), await DayAsync(app, "2026-08-16"));

        (await AddAsync(admin, page, "2026-08-15", "Independence Day")).ShouldRedirectTo(page);
        (await AddAsync(admin, page, "2026-08-16", "Sports day", kind: "WorkingDay")).ShouldRedirectTo(page);
        (await AddAsync(admin, page, "2026-11-07", "Diwali", last: "2026-11-10")).ShouldRedirectTo(page);
        Assert.Equal(new DayStatus(false, "Independence Day"), await DayAsync(app, "2026-08-15"));
        Assert.Equal(new DayStatus(true, "Sports day"), await DayAsync(app, "2026-08-16"));
        Assert.Equal([true, false, false, false, false, true], await Task.WhenAll(
            new[] { "06", "07", "08", "09", "10", "11" }.Select(async d => (await DayAsync(app, "2026-11-" + d))!.IsWorkingDay)));
        Assert.Equal(new DayStatus(true, null), await DayAsync(app, "2026-08-15", "BBB"));
        Assert.Null(await DayAsync(app, "2030-01-01"));

        // Saturday becomes free, and a deleted holiday follows the usual week again.
        await admin.PostAsync(page, page.Replace("/calendar", "/working-days"), ("days", "Friday"), ("days", "Monday"));
        Assert.Equal(new DayStatus(false, null), await DayAsync(app, "2026-08-22"));
        Assert.Equal(new DayStatus(true, null), await DayAsync(app, "2026-08-21"));
        var diwali = await app.InInstitutionAsync("AAA", db => db.CalendarDays.Where(d => d.Date == new DateOnly(2026, 11, 9)).Select(d => d.Id).SingleAsync());
        (await admin.PostAsync(page, $"{page}/{diwali}/delete")).ShouldRedirectTo(page);
        Assert.Equal(new DayStatus(true, null), await DayAsync(app, "2026-11-09"));
    }

    [Fact]
    public async Task Wrong_dates_are_refused_and_nothing_is_saved()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = await PageAsync(app);
        await AddAsync(admin, page, "2026-08-15", "Independence Day");
        await (await AddAsync(admin, page, "2026-08-10", "Break", last: "2026-08-20")).ShouldShowAsync("15 Aug 2026 is already in the list: Independence Day.");
        await (await AddAsync(admin, page, "2027-05-30", "Break", last: "2027-06-02")).ShouldShowAsync("The dates must be inside the academic year 2026-27.");
        await (await AddAsync(admin, page, "2026-09-10", "Break", last: "2026-09-01")).ShouldShowAsync("The last date cannot be before the first one.");
        await (await AddAsync(admin, page, "", "")).ShouldShowAsync("The Date field is required.");
        await admin.PostAsync(page, page.Replace("/calendar", "/working-days"));
        Assert.Contains("Choose at least one working day.", await admin.ReadAsync(page));
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.CalendarDays.CountAsync()));

        // The year cannot become shorter than its holidays.
        var year = page.Replace("/calendar", "");
        await admin.PostAsync(year, year, ("Input.Name", "2026-27"), ("Input.StartDate", "2026-06-01"), ("Input.EndDate", "2027-05-31"));
        await app.InInstitutionAsync("AAA", async db => { db.RemoveRange(await db.Terms.ToListAsync()); return await db.SaveChangesAsync(); });
        await admin.PostAsync(year, year, ("Input.Name", "2026-27"), ("Input.StartDate", "2026-09-01"), ("Input.EndDate", "2027-05-31"));
        Assert.Contains("Some holidays are outside these dates.", await admin.ReadAsync(year));
    }

    [Fact]
    public async Task Closed_year_keeps_its_calendar()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = await PageAsync(app);
        await AddAsync(admin, page, "2026-08-15", "Independence Day");
        var id = await app.InInstitutionAsync("AAA", db => db.CalendarDays.Select(d => d.Id).SingleAsync());
        await admin.PostAsync(page, page.Replace("/calendar", "/close"));
        await AddAsync(admin, page, "2026-08-20", "Break");
        Assert.Contains("The academic year 2026-27 is closed.", await admin.ReadAsync(page));
        await admin.PostAsync(page, page.Replace("/calendar", "/working-days"), ("days", "Monday"));
        Assert.Contains("The academic year 2026-27 is closed.", await admin.ReadAsync(page));
        await admin.PostAsync(page, $"{page}/{id}/delete");
        Assert.Contains("The academic year 2026-27 is closed.", await admin.ReadAsync(page));
        Assert.Equal((1, "123456"), await app.InInstitutionAsync("AAA", async db =>
            (await db.CalendarDays.CountAsync(), await db.AcademicYears.Select(y => y.WorkingDays).SingleAsync())));
    }

    private static async Task<string> PageAsync(TestApp app) =>
        $"/setup/years/{await app.InInstitutionAsync("AAA", db => db.AcademicYears.Select(y => y.Id).SingleAsync())}/calendar";

    private static Task<HttpResponseMessage> AddAsync(Browser admin, string page, string date, string name, string last = "", string kind = "Holiday") =>
        admin.PostAsync(page, page, ("New.Date", date), ("New.LastDate", last), ("New.Description", name), ("New.DayKind", kind));

    // What attendance and other modules will ask.
    private static Task<DayStatus?> DayAsync(TestApp app, string date, string code = "AAA") =>
        app.InInstitutionAsync(code, db => new AcademicYearService(db, new HttpContextAccessor()).GetDayAsync(DateOnly.Parse(date)));
}
