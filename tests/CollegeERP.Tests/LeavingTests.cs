using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class LeavingTests
{
    [Fact]
    public async Task Student_who_leaves_is_not_counted_but_every_record_stays()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        await school.AddStudentsAsync(3, "A", roll: true);
        var id = await school.StudentAsync("Student01");
        var classPage = $"/students/classes/{await school.YearAsync("2026-27")}/{await school.LevelAsync("Class 1")}_{await school.SectionAsync("2026-27", "Class 1", "A")}";

        async Task<string> LeaveAsync(string status, string date, string reason)
        {
            (await school.Admin.PostAsync($"/students/{id}", $"/students/{id}/leave", ("Status", status), ("Date", date), ("Reason", reason))).ShouldRedirectTo($"/students/{id}");
            return await school.Admin.ReadAsync($"/students/{id}");
        }

        Assert.Contains("Write the reason for leaving.", await LeaveAsync("Left", "2026-12-01", " "));
        Assert.Contains("The Date of leaving or completing field is required.", await LeaveAsync("Left", "", "Moved"));
        Assert.Contains("The date cannot be before the admission date, 10 Jun 2026.", await LeaveAsync("Left", "2026-06-01", "Moved"));
        Assert.Contains("Choose values from the lists.", await LeaveAsync("Cancelled", "2026-12-01", "Moved"));
        Assert.Equal(3, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying));

        var page = await LeaveAsync("Left", "2026-12-01", "Family moved to Pune");
        Assert.All(["Left", "01 Dec 2026", "Family moved to Pune", "2026-27"], text => Assert.Contains(text, page));
        Assert.Contains("Family moved to Pune", await school.Admin.ReadAsync($"/students/{id}/history"));
        Assert.Contains("Students found: 2", await school.Admin.ReadAsync("/students?status=Submitted"));
        Assert.Contains("Students found: 1", await school.Admin.ReadAsync("/students?status=Left"));
        var list = await school.Admin.ReadAsync(classPage);
        Assert.Contains("Students: 2", list);
        Assert.Contains("Student01", list);

        // The others are numbered from 1, and the one who left keeps the old number in the history.
        (await school.Admin.PostAsync(classPage, classPage + "/assign-roll-numbers", ("order", "Name"))).ShouldRedirectTo(classPage);
        Assert.Equal(["Student01 Class 1 A 1", "Student02 Class 1 A 1", "Student03 Class 1 A 2"], await school.PlacesAsync("2026-27"));

        // No new class, and no cancelling, but details can still be corrected.
        Assert.Equal(HttpStatusCode.NotFound, (await school.Admin.GetAsync($"/students/{id}/enrol")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await school.Admin.PostAsync("/students", $"/students/{id}/cancel", ("Reason", "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await school.Admin.GetAsync($"/students/{id}/edit")).StatusCode);

        // Recorded by mistake: back in the class, without the number that somebody else has now.
        (await school.Admin.PostAsync($"/students/{id}", $"/students/{id}/undo-leaving")).ShouldRedirectTo($"/students/{id}");
        Assert.Equal("Student01 Submitted  ", (await school.StatusesAsync())[0]);
        Assert.Equal(["Student01 Class 1 A -", "Student02 Class 1 A 1", "Student03 Class 1 A 2"], await school.PlacesAsync("2026-27"));
    }

    [Fact]
    public async Task Correcting_the_details_of_a_student_who_completed_keeps_the_status()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var id = await app.AdmitAsync(admin, "AAA", "Asha");
        var level = await app.InInstitutionAsync("AAA", db => db.Levels.Select(l => l.Id).SingleAsync());
        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.Select(y => y.Id).SingleAsync());
        // Not enrolled yet, so there is nothing to leave.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/students", $"/students/{id}/leave", ("Status", "Left"), ("Date", "2026-12-01"), ("Reason", "x"))).StatusCode);
        await admin.PostAsync($"/students/{id}/enrol", $"/students/{id}/enrol?year={year}", ("Input.Place", level.ToString()), ("Input.AdmissionDate", "2026-06-10"));
        await admin.PostAsync($"/students/{id}", $"/students/{id}/leave", ("Status", "Completed"), ("Date", "2027-05-31"));

        var edit = $"/students/{id}/edit";
        (await admin.PostAsync(edit, edit, [.. await app.StudentFieldsAsync("AAA", "Usha"), ("send", "true")])).ShouldRedirectTo($"/students/{id}");
        Assert.Equal(("Usha", StudentStatus.Completed), await app.InInstitutionAsync("AAA", async db => await db.Students.SingleAsync() is var s ? (s.FirstName, s.Status) : default));
    }

    [Fact]
    public async Task Student_with_a_second_programme_stays_when_one_is_completed()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var enrolment = (await school.AddStudentsAsync(1, null, "Class 2"))[0];
        await app.InInstitutionAsync("AAA", async db =>
        {
            var certificate = new Programme { Name = "Certificate", Code = "CERT", TermPatternId = await db.TermPatterns.Select(p => p.Id).SingleAsync() };
            var level = new Level { Name = "Course", ProgrammeId = certificate.Id };
            var first = await db.Enrolments.SingleAsync();
            db.AddRange(certificate, level, new Enrolment { StudentId = first.StudentId, AcademicYearId = first.AcademicYearId, ProgrammeId = certificate.Id, LevelId = level.Id });
            return await db.SaveChangesAsync();
        });

        await school.PromoteAsync(new() { [enrolment] = "Completed" }, "Class 2", more: [("Input.LeavingDate", "2027-05-31")]);
        Assert.Equal(["Student01 Submitted  "], await school.StatusesAsync());
        Assert.Equal(1, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Completed));

        // Leaving the institution ends what is still open.
        var id = await school.StudentAsync("Student01");
        await school.Admin.PostAsync($"/students/{id}", $"/students/{id}/leave", ("Status", "Left"), ("Date", "2027-05-31"), ("Reason", "Moved"));
        Assert.Equal((1, 1), (await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Completed), await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Left)));
    }

    [Fact]
    public async Task Third_year_student_shows_three_years_newest_first()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(1, "A", roll: true);
        await app.InInstitutionAsync("AAA", async db =>
        {
            var programme = await db.Programmes.SingleAsync();
            (await db.Levels.SingleAsync(l => l.Name == "Class 2")).IsFinal = false;
            var subject = new Subject { Name = "English", Code = "ENG" };
            var enrolment = await db.Enrolments.SingleAsync();
            db.AddRange(new Level { Name = "Class 3", Order = 3, ProgrammeId = programme.Id }, subject,
                new AcademicYear { Name = "2028-29", StartDate = new(2028, 6, 1), EndDate = new(2029, 5, 31) },
                new EnrolmentSubject { StudentId = enrolment.StudentId, EnrolmentId = enrolment.Id, SubjectId = subject.Id });
            return await db.SaveChangesAsync();
        });

        await school.PromoteAsync(new() { [students[0]] = "Promoted" });
        var second = await app.InInstitutionAsync("AAA", db => db.Enrolments.Where(e => e.AcademicYear!.Name == "2027-28").Select(e => e.Id).SingleAsync());
        await school.PromoteAsync(new() { [second] = "PromotedWithPending" }, "Class 2", null, from: "2027-28", to: "2028-29");

        var id = await school.StudentAsync("Student01");
        var page = await school.Admin.ReadAsync($"/students/{id}");
        var history = page[page.IndexOf("id=\"enrolments\"", StringComparison.Ordinal)..];
        var wanted = new[] { "2028-29", "Class 3", "Studying", "2027-28", "Class 2", "Promoted with pending subjects", "2026-27", "Class 1 – A", "Promoted", "Roll number: 1", "English" };
        var at = 0;
        foreach (var text in wanted)
        {
            var next = history.IndexOf(text, at, StringComparison.Ordinal);
            Assert.True(next >= 0, $"{text} is missing or in the wrong place.");
            at = next + text.Length;
        }

        Assert.Equal("N1", await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.EnrolmentNumber).SingleAsync()));
    }
}
