using System.Net;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class PromotionTests
{
    private const string Page = "/students/promotions";

    [Fact]
    public async Task Forty_students_with_two_repeating_move_in_one_step_and_last_year_stays()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(40, "A");
        var before = await school.PlacesAsync("2026-27");

        var form = await school.Admin.ReadAsync(school.Promote());
        Assert.Contains("Primary – Class 1", form);
        // Nothing is saved by looking.
        Assert.Equal(40, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying));

        (await school.PromoteAsync(students.ToDictionary(s => s, s => s == students[3] || s == students[7] ? "Repeating" : "Promoted"))).ShouldRedirectTo(Page);
        Assert.Contains("The outcome of 40 students was saved.", await school.Admin.ReadAsync(Page));
        Assert.Equal(before, await school.PlacesAsync("2026-27"));
        var after = await school.PlacesAsync("2027-28");
        Assert.Equal((38, 2), (after.Count(p => p.EndsWith("Class 2 A -")), after.Count(p => p.EndsWith("Class 1 A -"))));
        Assert.Equal(["Student04 Class 1 A -", "Student08 Class 1 A -"], after.Where(p => p.Contains("Class 1")));

        // The number is permanent, and the student page shows both years.
        var id = await school.StudentAsync("Student01");
        Assert.Equal("N1", await app.InInstitutionAsync("AAA", db => db.Students.Where(s => s.Id == id).Select(s => s.EnrolmentNumber).SingleAsync()));
        var page = await school.Admin.ReadAsync($"/students/{id}");
        Assert.All(["2026-27", "2027-28", "Promoted", "Studying"], text => Assert.Contains(text, page));
        Assert.Contains("Every student of this year has an outcome.", await school.Admin.ReadAsync(Page));
    }

    [Fact]
    public async Task Failure_in_the_middle_saves_nothing()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(5, "A");
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER Fail BEFORE INSERT ON Enrolments WHEN (SELECT COUNT(*) FROM Enrolments) >= 8 BEGIN SELECT RAISE(ABORT, 'full disk'); END"));
        var audit = await app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync());

        var response = await school.PromoteAsync(students.ToDictionary(s => s, _ => "Promoted"));
        await response.ShouldShowAsync("Nothing was saved.");
        Assert.Equal((5, 0, audit), await app.InInstitutionAsync("AAA", async db =>
            (await db.Enrolments.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying), await db.PromotionBatches.CountAsync(), await db.AuditEntries.CountAsync())));
        Assert.Empty(await school.PlacesAsync("2027-28"));
    }

    [Fact]
    public async Task Final_level_completes_and_needs_no_next_year()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app, nextYear: false);
        var students = await school.AddStudentsAsync(3, null, "Class 2");
        var form = await school.Admin.ReadAsync(school.Promote("Class 2"));
        Assert.Contains("<option value=\"Completed\" selected=\"selected\">", form);
        Assert.DoesNotContain("value=\"Promoted\"", form);

        var outcomes = new Dictionary<Guid, string> { [students[0]] = "Completed", [students[1]] = "Left", [students[2]] = "" };
        await (await school.PromoteAsync(outcomes, "Class 2")).ShouldShowAsync("Write the date for students who leave or complete");
        await (await school.PromoteAsync(outcomes, "Class 2", more: [("Input.LeavingDate", "2027-05-31")])).ShouldShowAsync("Write the date for students who leave or complete");
        (await school.PromoteAsync(outcomes, "Class 2", more: [("Input.LeavingDate", "2027-05-31"), ("Input.LeavingReason", "Moved to Pune")])).ShouldRedirectTo(Page);

        Assert.Equal(["Student01 Completed 2027-05-31 ", "Student02 Left 2027-05-31 Moved to Pune", "Student03 Submitted  "], await school.StatusesAsync());
        // The one without an outcome is still waiting.
        var again = await school.Admin.ReadAsync(school.Promote("Class 2"));
        Assert.Contains("Student03", again);
        Assert.DoesNotContain("Student01", again);

        // Undone: everybody is back.
        await school.UndoAsync();
        Assert.Equal(["Student01 Submitted  ", "Student02 Submitted  ", "Student03 Submitted  "], await school.StatusesAsync());
        Assert.Equal(3, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying));
    }

    [Fact]
    public async Task Undo_removes_the_new_enrolments_with_their_subjects()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(3, "A");
        await school.PromoteAsync(students.ToDictionary(s => s, _ => "PromotedWithPending"));
        await app.InInstitutionAsync("AAA", async db =>
        {
            var subject = new Subject { Name = "English", Code = "ENG" };
            var enrolment = await db.Enrolments.Where(e => e.AcademicYear!.Name == "2027-28").FirstAsync();
            db.AddRange(subject, new EnrolmentSubject { StudentId = enrolment.StudentId, EnrolmentId = enrolment.Id, SubjectId = subject.Id });
            return await db.SaveChangesAsync();
        });

        await school.UndoAsync();
        Assert.Contains("The promotion was undone.", await school.Admin.ReadAsync(Page));
        Assert.Empty(await school.PlacesAsync("2027-28"));
        Assert.Equal((0, 0), await app.InInstitutionAsync("AAA", async db => (await db.EnrolmentSubjects.CountAsync(), await db.PromotionBatches.CountAsync())));
        Assert.Equal(3, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying));
        // And the class can be moved again.
        (await school.PromoteAsync(students.ToDictionary(s => s, _ => "Promoted"))).ShouldRedirectTo(Page);
    }

    [Fact]
    public async Task Undo_is_refused_when_later_records_exist()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(2, "A");
        await school.PromoteAsync(students.ToDictionary(s => s, _ => "Promoted"));

        // Like the tables that attendance, results and fees will have.
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE Attendance (InstitutionId TEXT NOT NULL, EnrolmentId TEXT NOT NULL,
                FOREIGN KEY (InstitutionId, EnrolmentId) REFERENCES Enrolments (InstitutionId, Id) ON DELETE RESTRICT);
            INSERT INTO Attendance SELECT InstitutionId, Id FROM Enrolments WHERE CreatedBatchId IS NOT NULL LIMIT 1;
            """));
        await RefusedAsync();
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync("DROP TABLE Attendance"));

        // A later decision about one of the students.
        var student = await school.StudentAsync("Student01");
        await school.Admin.PostAsync($"/students/{student}", $"/students/{student}/leave", ("Status", "Left"), ("Date", "2027-08-01"), ("Reason", "Moved"));
        await RefusedAsync();

        await school.Admin.PostAsync($"/students/{student}", $"/students/{student}/undo-leaving");
        await school.CloseAsync("2027-28");
        await school.UndoAsync();
        Assert.Contains("The academic year 2027-28 is closed.", await school.Admin.ReadAsync(Page));
        Assert.Equal(2, (await school.PlacesAsync("2027-28")).Count);

        async Task RefusedAsync()
        {
            await school.UndoAsync();
            Assert.Contains("later records depend on it", await school.Admin.ReadAsync(Page));
            Assert.Equal((2, 2), ((await school.PlacesAsync("2027-28")).Count, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Promoted)));
        }
    }

    [Fact]
    public async Task Sections_are_chosen_and_a_full_one_asks_first()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var a = await school.AddStudentsAsync(2, "A");
        var b = await school.AddStudentsAsync(2, "B");
        var small = await school.SectionAsync("2027-28", "Class 2", "Small", 3);
        var (sectionA, sectionB) = (await school.SectionAsync("2026-27", "Class 1", "A"), await school.SectionAsync("2026-27", "Class 1", "B"));
        (string, string)[] sections = [($"Input.Sections[{sectionA}]", small.ToString()), ($"Input.Sections[{sectionB}]", small.ToString())];
        var everyone = a.Concat(b).ToDictionary(s => s, _ => "Promoted");

        var response = await school.PromoteAsync(everyone, more: sections);
        await response.ShouldShowAsync("Class 2 Small would have 4 students, but its capacity is 3.");
        await response.ShouldShowAsync("Place the students there anyway.");
        Assert.Empty(await school.PlacesAsync("2027-28"));
        (await school.PromoteAsync(everyone, more: [.. sections, ("Input.ConfirmFull", "true")])).ShouldRedirectTo(Page);
        Assert.Equal(4, (await school.PlacesAsync("2027-28")).Count(p => p.EndsWith("Class 2 Small -")));
    }

    [Fact]
    public async Task One_section_can_move_alone_and_nobody_moves_twice()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var a = await school.AddStudentsAsync(2, "A");
        var b = await school.AddStudentsAsync(2, "B");
        // Placed in the new year by hand.
        await app.InInstitutionAsync("AAA", async db =>
        {
            var level = await db.Levels.SingleAsync(l => l.Name == "Class 2");
            db.Add(new Enrolment
            {
                StudentId = await db.Enrolments.Where(e => e.Id == b[0]).Select(e => e.StudentId).SingleAsync(), LevelId = level.Id, ProgrammeId = level.ProgrammeId,
                AcademicYearId = await db.AcademicYears.Where(y => y.Name == "2027-28").Select(y => y.Id).SingleAsync()
            });
            return await db.SaveChangesAsync();
        });

        var section = await school.SectionAsync("2026-27", "Class 1", "A");
        (await school.PromoteAsync(a.ToDictionary(s => s, _ => "Promoted"), section: section)).ShouldRedirectTo(Page);
        Assert.Equal(3, (await school.PlacesAsync("2027-28")).Count);

        // The page was opened before the class changed.
        await (await school.PromoteAsync(a.Concat(b).ToDictionary(s => s, _ => "Promoted"))).ShouldShowAsync("The class has changed since you opened this page.");
        Assert.Contains("Already enrolled in 2027-28", await school.Admin.ReadAsync(school.Promote()));
        (await school.PromoteAsync(new() { [b[1]] = "Promoted" })).ShouldRedirectTo(Page);
        // Somebody else was faster, and nobody is left on the page.
        await (await school.PromoteAsync(new() { [b[1]] = "Promoted" })).ShouldShowAsync("The class has changed since you opened this page.");
        Assert.Equal(4, (await school.PlacesAsync("2027-28")).Count);

        // Wrong values and an empty choice.
        var c = await school.AddStudentsAsync(1, "A");
        await (await school.PromoteAsync(new() { [c[0]] = "Studying" })).ShouldShowAsync("Choose values from the lists.");
        await (await school.PromoteAsync(new() { [c[0]] = "" })).ShouldShowAsync("Choose an outcome for at least one student.");
        await school.CloseAsync("2026-27");
        Assert.Equal(HttpStatusCode.NotFound, (await school.Admin.GetAsync(school.Promote())).StatusCode);
        await (await school.PromoteAsync(new() { [c[0]] = "Promoted" }, formPage: Page)).ShouldShowAsync("The academic year 2026-27 is closed.");
    }

    [Fact]
    public async Task Class_with_more_than_a_thousand_students_can_be_moved()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(1100, null);
        (await school.PromoteAsync(students.ToDictionary(s => s, _ => "Promoted"))).ShouldRedirectTo(Page);
        Assert.Equal(1100, (await school.PlacesAsync("2027-28")).Count);
    }

    [Fact]
    public async Task Another_institution_cannot_move_or_undo_anything()
    {
        using var app = await TestApp.StartAsync();
        var school = await PromotionSchool.CreateAsync(app);
        var students = await school.AddStudentsAsync(1, "A");
        var stranger = await app.SchoolAsync("BBB");
        var student = await school.StudentAsync("Student01");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(school.Promote())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup/subjects", school.Promote(), ($"Input.Outcomes[{students[0]}]", "Left"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup/subjects", $"/students/{student}/leave", ("Status", "Left"), ("Date", "2027-01-01"), ("Reason", "x"))).StatusCode);
        Assert.Equal(1, await school.CountAsync(e => e.Outcome == EnrolmentOutcome.Studying));

        await school.PromoteAsync(new() { [students[0]] = "Promoted" });
        var batch = await app.InInstitutionAsync("AAA", db => db.PromotionBatches.Select(b => b.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup/subjects", $"{Page}/{batch}/undo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/setup/subjects", $"/students/{student}/undo-leaving")).StatusCode);
        Assert.Single(await school.PlacesAsync("2027-28"));

        var clerk = await app.FirstSignInAsync("AAA", "clerk", await school.Admin.AddUserAsync("clerk", "Staff"));
        Assert.NotEqual(HttpStatusCode.OK, (await clerk.GetAsync(Page)).StatusCode);
    }
}
