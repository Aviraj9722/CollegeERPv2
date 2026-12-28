using System.Net;
using System.Text.RegularExpressions;
using CollegeERP.Models;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CollegeERP.Tests;

// Two institutions with one user of each role. The addresses come from the application, so a new page is checked too.
public sealed class TwoInstitutionsTests
{
    // Enough for every form with an ID in its address, so a refusal is not only a missing field.
    private static readonly (string, string)[] AnyForm =
    [
        ("active", "false"), ("documentType", "Resume"),
        ("type", "Resume"), ("enabled", "Students"),
        ("Input.Name", "Changed"), ("Input.Code", "X1"), ("Input.Order", "5"), ("Input.StartDate", "2026-06-01"), ("Input.EndDate", "2027-05-31"),
        ("Input.FullName", "Changed"), ("Input.Roles", "Staff"), ("Input.FirstName", "Changed"), ("Input.Type", "School"),
        ("Input.AdmissionDate", "2026-07-01"), ("Input.Reason", "Changed"), ("Input.Status", "Left"), ("Input.Date", "2026-07-01"),
        ("New.Date", "2026-08-16"), ("New.Description", "Changed"), ("days", "Monday"),
        ("NewLevel.Name", "Changed"), ("NewLevel.Order", "5"), ("New.Name", "Changed")
    ];

    private sealed record School(string Code, IReadOnlyList<Browser> Users, IReadOnlyDictionary<string, string> Ids);

    [Fact]
    public async Task No_user_opens_or_changes_anything_of_the_other_institution()
    {
        using var app = await TestApp.StartAsync();
        var (first, second) = (await CreateAsync(app, "AAA"), await CreateAsync(app, "BBB"));
        var addresses = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Select(m => (Method: m, Path: "/" + e.RoutePattern.RawText!.TrimStart('/'))) ?? [])
            .Distinct().ToList();
        var withId = addresses.Where(a => Regex.IsMatch(a.Path, @"\{(\w*[iI]d)\b")).ToList();
        Assert.NotEmpty(withId);

        foreach (var (visitors, owner) in new[] { (first, second), (second, first) })
        {
            var before = await StateAsync(app, owner.Code);
            var wrong = new List<string>();
            foreach (var (user, number) in visitors.Users.Select((u, i) => (u, i)))
            {
                foreach (var (method, path) in withId)
                {
                    var address = Fill(path, owner.Ids);
                    var response = method == "GET" ? await user.GetAsync(address) : await user.PostAsync("/", address, FormFor(owner));
                    var refused = response.StatusCode == HttpStatusCode.NotFound ||
                        response.Headers.Location is { } to && to.OriginalString.Contains("/access-denied");
                    if (!refused) wrong.Add($"user {number}: {method} {path} -> {(int)response.StatusCode} {response.Headers.Location}");
                }

                // The other institution's IDs as filters, and every page without an ID.
                var pages = addresses.Where(a => a.Method == "GET" && !a.Path.Contains('{')).Select(a => a.Path).Concat(
                [
                    $"/students?year={owner.Ids["year"]}&level={owner.Ids["level"]}", $"/students/create?copyFrom={owner.Ids["student"]}",
                    $"/students/classes?year={owner.Ids["year"]}", $"/setup/sections?year={owner.Ids["year"]}",
                    $"/setup/subject-groups?year={owner.Ids["year"]}", $"/students/promotions?year={owner.Ids["year"]}",
                    $"/students/promotions/create?from={owner.Ids["year"]}&level={owner.Ids["level"]}",
                    $"/students/reports/ClassList?year={owner.Ids["year"]}&level={owner.Ids["level"]}"
                ]);
                foreach (var page in pages)
                {
                    var html = WebUtility.HtmlDecode(await (await user.GetAsync(page)).Content.ReadAsStringAsync());
                    if (html.Contains("Secret " + owner.Code)) wrong.Add($"user {number}: {page} shows a name of {owner.Code}");
                }
            }

            Assert.True(wrong.Count == 0, string.Join("\n", wrong));
            Assert.Equal(before, await StateAsync(app, owner.Code));
        }

        // The same addresses do work for the owner, so the refusals above are about the institution.
        foreach (var (_, path) in withId.Where(a => a.Method == "GET" && !a.Path.StartsWith("/admin")))
        {
            Assert.Equal((path, HttpStatusCode.OK), (path, (await second.Users[0].GetAsync(Fill(path, second.Ids))).StatusCode));
        }
    }

    private static (string, string)[] FormFor(School owner) =>
    [
        .. AnyForm, ("Input.TermPatternId", owner.Ids["pattern"]), ("Input.LevelId", owner.Ids["level"]), ("New.LevelId", owner.Ids["level"]),
        ("Input.Place", owner.Ids["level"]), ("year", owner.Ids["year"]), ("from", owner.Ids["year"]), ("groupId", owner.Ids["group"])
    ];

    private static string Fill(string path, IReadOnlyDictionary<string, string> ids)
    {
        var record = new (string Start, string Id)[]
        {
            ("/admin/institutions/", "institution"), ("/institution/users/", "user"), ("/institution/staff/", "staff"),
            ("/students/enrolments/", "enrolment"), ("/students/promotions/", "batch"), ("/students/", "student"),
            ("/setup/list-values/", "value"), ("/setup/extra-fields/", "field"), ("/setup/required-documents/", "required"),
            ("/setup/years/", "year"), ("/setup/term-patterns/", "pattern"), ("/setup/programmes/", "programme"), ("/setup/levels/", "level"),
            ("/setup/sections/", "section"), ("/setup/subjects/", "subject"), ("/setup/subject-groups/", "group")
        }.FirstOrDefault(r => path.StartsWith(r.Start)).Id;
        Assert.True(record is not null, $"Say above which record the ID in {path} belongs to.");
        return Regex.Replace(path, @"\{(\w+)[^}]*\}", m => m.Groups[1].Value switch
        {
            "id" => ids[record!],
            "yearId" => ids["year"],
            "dayId" => ids["day"],
            "place" => ids["level"],
            "userId" => ids["user"],
            "documentId" => ids[record == "staff" ? "staffDocument" : "document"],
            _ => throw new InvalidOperationException($"Say here what {m.Value} in {path} is.")
        });
    }

    // What the other institution has, and how often it was changed. Every change is in the audit trail.
    private static Task<string> StateAsync(TestApp app, string code) => app.InInstitutionAsync(code, async db =>
    {
        var id = await db.Institutions.Where(i => i.Code == code).Select(i => i.Id).SingleAsync();
        var users = await db.Users.Where(u => u.InstitutionId == id).OrderBy(u => u.Id).Select(u => u.FullName + u.IsActive + u.PasswordHash).ToListAsync();
        return $"{await db.AuditEntries.CountAsync()} {await db.Students.CountAsync()} {await db.StoredFiles.CountAsync()} {string.Join(",", users)}";
    });

    private static async Task<School> CreateAsync(TestApp app, string code)
    {
        var secret = "Secret " + code;
        var admin = await app.SchoolAsync(code, secret + " programme", secret + " level");
        var accountant = await app.FirstSignInAsync(code, "accounts", await admin.AddUserAsync("accounts", "Accountant"));
        var clerk = await app.FirstSignInAsync(code, "clerk", await admin.AddUserAsync("clerk", "Staff"));
        var clerkId = await app.UserIdAsync(code, "clerk");
        var picture = PictureBytes();
        var fields = await app.StudentFieldsAsync(code, secret + " student", ("send", "true"));
        var admitted = await admin.UploadAsync("/students/create", "/students/create", fields, ("Input.Photo", "a.png", picture), ("Input.Signature", "b.png", picture));
        admitted.ShouldRedirectTo("/students/");
        var student = Guid.Parse(admitted.Headers.Location!.OriginalString.Split('/')[2]);
        var added = await admin.PostAsync("/institution/staff/create", "/institution/staff/create", ("Name", secret + " staff"));
        var staff = added.Headers.Location!.OriginalString;
        await admin.UploadAsync(staff, staff + "/documents", [("type", "Resume")], ("file", "a.pdf", "%PDF-1"u8.ToArray()));

        var ids = await app.InInstitutionAsync(code, async db =>
        {
            var year = await db.AcademicYears.SingleAsync();
            var level = await db.Levels.SingleAsync();
            var staffDocument = await db.StaffDocuments.SingleAsync();
            var section = new Section { Name = secret + " section", AcademicYearId = year.Id, LevelId = level.Id };
            var day = new CalendarDay { Description = secret + " day", AcademicYearId = year.Id, Date = new DateOnly(2026, 8, 15) };
            var subject = new Subject { Name = secret + " subject", Code = "S1" };
            var group = new SubjectGroup { Name = secret + " group", AcademicYearId = year.Id, LevelId = level.Id };
            var value = new LookupValue { List = LookupList.Category, Value = secret + " value" };
            var field = new CustomField { Label = secret + " field" };
            var required = new RequiredDocument { DocumentType = secret + " paper" };
            var document = new StudentDocument { StudentId = student, DocumentType = secret + " paper", FileId = staffDocument.FileId };
            // Enrolled in the class, so a second enrolment page is for a student who has none.
            var enrolled = new Student { FirstName = secret + " pupil", Status = StudentStatus.Submitted, AdmissionYearId = year.Id, LevelId = level.Id };
            var enrolment = new Enrolment { StudentId = enrolled.Id, AcademicYearId = year.Id, ProgrammeId = level.ProgrammeId, LevelId = level.Id };
            var batch = new PromotionBatch { FromYearId = year.Id, LevelId = level.Id };
            db.AddRange(section, day, subject, group, value, field, required, document, enrolled, enrolment, batch, new UserModule { UserId = clerkId, Module = Module.Students });
            await db.SaveChangesAsync();
            return new Dictionary<string, Guid>
            {
                ["institution"] = year.InstitutionId, ["student"] = student, ["document"] = document.Id, ["enrolment"] = enrolment.Id, ["batch"] = batch.Id,
                ["value"] = value.Id, ["field"] = field.Id, ["required"] = required.Id, ["year"] = year.Id, ["pattern"] = (await db.TermPatterns.SingleAsync()).Id,
                ["programme"] = level.ProgrammeId, ["level"] = level.Id, ["section"] = section.Id, ["day"] = day.Id, ["subject"] = subject.Id, ["group"] = group.Id,
                ["staff"] = staffDocument.StaffProfileId, ["staffDocument"] = staffDocument.Id
            }.ToDictionary(i => i.Key, i => i.Value.ToString());
        });
        ids["user"] = clerkId;
        return new School(code, [admin, accountant, clerk], ids);
    }

    private static byte[] PictureBytes()
    {
        using var bitmap = new SkiaSharp.SKBitmap(10, 10);
        using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }
}
