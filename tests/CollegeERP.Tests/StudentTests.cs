using System.Net;
using System.Text.RegularExpressions;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace CollegeERP.Tests;

public sealed class StudentTests
{
    [Fact]
    public async Task Draft_needs_only_a_name_and_a_failed_submission_keeps_everything()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var response = await admin.PostAsync("/students/create", "/students/create", ("Input.FirstName", "Asha"), ("send", "false"));
        var page = response.Headers.Location!.OriginalString;
        Assert.Contains("Draft", await admin.ReadAsync(page));

        response = await admin.PostAsync(page + "/edit", page + "/edit", ("Input.FirstName", "Asha"), ("Input.LastName", "Patil"),
            ("Input.PermanentAddress.District", "Pune"), ("Input.Guardians[0].Name", "Sunita"), ("send", "true"));
        response.ShouldRedirectTo(page + "/edit?check=true");
        var form = await admin.ReadAsync(page + "/edit?check=true");
        foreach (var text in new[] { "The Date of birth field is required.", "The Gender field is required.", "The Level field is required.", "Patil", "Pune", "Sunita" })
        {
            Assert.Contains(text, form);
        }

        Assert.Equal(StudentStatus.Draft, await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.Status).SingleAsync()));
        (await admin.PostAsync(page + "/edit", page + "/edit", [.. await app.StudentFieldsAsync("AAA", "Asha"), ("send", "true")])).ShouldRedirectTo(page);
        Assert.Equal(StudentStatus.Submitted, await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.Status).SingleAsync()));

        // No name: nothing is saved, and the rest is still in the form.
        await (await admin.PostAsync("/students/create", "/students/create", ("Input.LastName", "Kulkarni"))).ShouldShowAsync("Kulkarni");
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.Students.CountAsync()));
    }

    [Fact]
    public async Task Duplicate_is_shown_with_a_link_and_can_be_confirmed_but_never_across_institutions()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var other = await app.SchoolAsync("BBB");
        (string, string)[] details = [("Input.LastName", "Patil"), ("Input.Mobile", "98220 11111"), ("Input.IdentityNumber", "1234 5678 9012")];
        var first = await app.AdmitAsync(admin, "AAA", "Asha", details);

        // Exactly the same person elsewhere: AdmitAsync succeeds, so there was no warning.
        await app.AdmitAsync(other, "BBB", "Asha", details);

        (string, string)[][] duplicates =
        [
            [("Input.FirstName", "ASHA"), ("Input.LastName", "patil"), ("Input.DateOfBirth", "2020-04-05")],
            [("Input.FirstName", "Usha"), ("Input.Mobile", "9822011111")],
            [("Input.FirstName", "Usha"), ("Input.IdentityNumber", "123456789012")]
        ];
        foreach (var fields in duplicates)
        {
            await (await admin.PostAsync("/students/create", "/students/create", fields)).ShouldShowAsync($"/students/{first}");
        }

        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.Students.CountAsync()));
        (await admin.PostAsync("/students/create", "/students/create", [.. duplicates[0], ("Input.ConfirmDuplicate", "true")])).ShouldRedirectTo("/students/");
        Assert.Equal(2, await app.InInstitutionAsync("AAA", db => db.Students.CountAsync()));
    }

    [Fact]
    public async Task Copy_fills_in_the_details_and_leaves_the_source_unchanged()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var stranger = await app.SchoolAsync("BBB");
        var source = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.LastName", "Patil"), ("Input.Mobile", "9822011111"),
            ("Input.IdentityNumber", "123456789012"), ("Input.PermanentAddress.District", "Pune"), ("Input.Guardians[0].Name", "Sunita"));
        var before = await SnapshotAsync();

        var form = await admin.ReadAsync($"/students/create?copyFrom={source}");
        foreach (var text in new[] { "Asha", "Patil", "Pune", "Sunita" })
        {
            Assert.Contains($"value=\"{text}\"", form);
        }

        Assert.DoesNotContain("123456789012", form);
        var copy = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.CopiedFromId", source), ("Input.LastName", "Deshmukh"),
            ("Input.PermanentAddress.District", "Satara"), ("Input.Guardians[0].Name", "Sunita"));
        Assert.Equal(before, await SnapshotAsync());
        Assert.Contains("9012", await admin.ReadAsync($"/students/{copy}"));

        // Another institution can neither open nor use the source.
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/students/create?copyFrom={source}")).StatusCode);
        var stolen = await app.AdmitAsync(stranger, "BBB", "Usha", ("Input.CopiedFromId", source));
        Assert.DoesNotContain("9012", await stranger.ReadAsync($"/students/{stolen}"));

        Task<string> SnapshotAsync() => app.InInstitutionAsync("AAA", async db =>
        {
            var s = await db.Students.Include(s => s.Addresses).Include(s => s.Guardians).SingleAsync(s => s.Id == Guid.Parse(source));
            return $"{s.FullName}|{s.Mobile}|{s.EncryptedIdentityNumber}|{s.Addresses.Single().Id}|{s.Addresses.Single().District}|{s.Guardians.Single().Id}|{s.Guardians.Single().Name}";
        });
    }

    [Fact]
    public async Task Search_finds_parts_of_names_and_mobiles_and_filters_and_pages()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await app.AdmitAsync(admin, "AAA", "Asha", ("Input.LastName", "Patil"), ("Input.Mobile", "98220-11111"), ("Input.RegionalName", "आशा पाटील"));
        await app.AdmitAsync(admin, "AAA", "Ravi", ("Input.LastName", "Joshi"), ("Input.Gender", "Male"));
        await admin.ReadAsync("/"); // Shows the "was saved" message, which has the name in it.
        foreach (var query in new[] { "q=pat", "q=PAT", "q=asha+patil", "q=22011", "q=पाटी", "gender=Female" })
        {
            var list = await admin.ReadAsync("/students?" + query);
            Assert.True(list.Contains("Asha Patil") && !list.Contains("Ravi Joshi"), query);
        }

        // Signs with a meaning in searches are ordinary letters here.
        Assert.Contains("Students found: 0", await admin.ReadAsync("/students?q=%25"));
        Assert.Contains("Students found: 0", await admin.ReadAsync("/students?status=Draft"));

        await app.InInstitutionAsync("AAA", db =>
        {
            db.Students.AddRange(Enumerable.Range(0, 60).Select(i => new Student { FirstName = $"Zoya{i:00}" }));
            return db.SaveChangesAsync();
        });
        var page = await admin.ReadAsync("/students?q=zoya&year=all&page=2");
        Assert.Contains("Page 2 of 2", page);
        Assert.Contains("Zoya59", page);
        Assert.DoesNotContain("Zoya00", page);
        Assert.Contains("Page 2 of 2", await admin.ReadAsync("/students?q=zoya&year=all&page=99"));
    }

    [Fact]
    public async Task Cancelled_admission_stays_searchable_and_nothing_deletes_a_student()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var id = await app.AdmitAsync(admin, "AAA", "Asha");
        var page = $"/students/{id}";
        await admin.PostAsync(page, page + "/cancel", ("Reason", " "));
        Assert.Contains("The Reason for cancelling field is required.", await admin.ReadAsync(page));
        await admin.PostAsync(page, page + "/cancel", ("Reason", "Moved away"));
        Assert.Contains("Moved away", await admin.ReadAsync(page));
        Assert.Contains("Asha", await admin.ReadAsync("/students?status=Cancelled"));
        Assert.Contains("Moved away", await admin.ReadAsync(page + "/history"));

        // It can no longer be changed.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(page + "/edit")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/students", page + "/edit", await app.StudentFieldsAsync("AAA", "Usha"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/students", page + "/delete")).StatusCode);
        var actions = typeof(Controllers.StudentsController).GetMethods().Select(m => m.Name);
        Assert.DoesNotContain(actions, name => name.Contains("Delete") || name.Contains("Remove"));
        Assert.Equal("Asha", await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.FirstName).SingleAsync()));
    }

    [Fact]
    public async Task Admission_of_a_closed_year_is_fixed_but_personal_details_can_be_corrected()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = "/students/" + await app.AdmitAsync(admin, "AAA", "Asha");
        var fields = await app.StudentFieldsAsync("AAA", "Asha");
        var year = await app.InInstitutionAsync("AAA", db => db.AcademicYears.Select(y => y.Id).SingleAsync());
        var programme = await app.InInstitutionAsync("AAA", db => db.Programmes.Select(p => p.Id).SingleAsync());
        await admin.PostAsync($"/setup/programmes/{programme}", $"/setup/programmes/{programme}/levels", ("NewLevel.Name", "Class 2"), ("NewLevel.Order", "2"));
        var other = await app.InInstitutionAsync("AAA", db => db.Levels.Where(l => l.Name == "Class 2").Select(l => l.Id).SingleAsync());
        await admin.PostAsync($"/setup/years/{year}", $"/setup/years/{year}/close");

        const string message = "The academic year 2026-27 is closed.";
        await (await admin.PostAsync(page + "/edit", page + "/edit", [.. fields.Where(f => f.Name != "Input.LevelId"), ("Input.LevelId", other.ToString())])).ShouldShowAsync(message);
        await admin.PostAsync(page, page + "/cancel", ("Reason", "Mistake"));
        Assert.Contains(message, await admin.ReadAsync(page));
        (await admin.PostAsync(page + "/edit", page + "/edit", [.. fields, ("Input.Mobile", "9822011111")])).ShouldRedirectTo(page);
        var student = await app.InInstitutionAsync("AAA", db => db.Students.SingleAsync());
        Assert.Equal((StudentStatus.Submitted, "9822011111"), (student.Status, student.Mobile));
        Assert.NotEqual(other, student.LevelId);
    }

    [Fact]
    public async Task Identity_number_is_masked_and_each_view_of_the_full_number_is_recorded()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = "/students/" + await app.AdmitAsync(admin, "AAA", "Asha", ("Input.IdentityNumber", "1234 5678 9012"));
        var clerk = await ClerkAsync(app, admin);
        foreach (var url in new[] { page, page + "/edit" })
        {
            var html = await clerk.ReadAsync(url);
            Assert.Contains("9012", html);
            Assert.DoesNotContain("5678", html);
        }

        (await clerk.PostAsync(page, page + "/identity-number")).ShouldRedirectTo("/access-denied");
        (await clerk.GetAsync(page + "/history")).ShouldRedirectTo("/access-denied");
        Assert.Equal(0, await ViewsAsync());

        var response = await admin.PostAsync(page, page + "/identity-number");
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Contains("123456789012", (await response.Content.ReadAsStringAsync()).Replace(" ", ""));
        Assert.Equal(1, await ViewsAsync());
        var history = await admin.ReadAsync(page + "/history");
        Assert.Contains("Viewed", history);
        Assert.DoesNotContain("5678", history);

        Task<int> ViewsAsync() => app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync(e => e.Action == AuditAction.Viewed));
    }

    [Fact]
    public async Task Photo_and_signature_are_made_smaller_and_wrong_files_are_refused()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var fields = await app.StudentFieldsAsync("AAA", "Asha", ("send", "true"));

        // A phone picture lies on its side, with a note to turn it. Its left half is red, so the top must be red afterwards.
        var response = await admin.UploadAsync("/students/create", "/students/create", fields,
            ("Input.Photo", "me.jpg", Turned(Picture(1600, 1200, SKEncodedImageFormat.Jpeg))), ("Input.Signature", "sign.png", Picture(300, 100, SKEncodedImageFormat.Png)));
        response.ShouldRedirectTo("/students/");
        var page = response.Headers.Location!.OriginalString;
        using var photo = SKBitmap.Decode(await (await admin.GetAsync(page + "/photo")).Content.ReadAsByteArrayAsync());
        Assert.Equal((450, 600), (photo.Width, photo.Height));
        Assert.True(photo.GetPixel(225, 50).Red > 200 && photo.GetPixel(225, 550).Blue > 200);
        using var signature = SKBitmap.Decode(await (await admin.GetAsync(page + "/signature")).Content.ReadAsByteArrayAsync());
        Assert.Equal((300, 100), (signature.Width, signature.Height));

        var before = await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.PhotoFileId).SingleAsync());
        (byte[] Content, string Message)[] wrong =
        [
            ("MZ this is a program"u8.ToArray(), "Choose a JPG or PNG picture."),
            ("%PDF-1.7 a document"u8.ToArray(), "Choose a JPG or PNG picture."),
            ([0xFF, 0xD8, 0xFF, 0, 0, 0], "Choose a JPG or PNG picture."),
            (Padded(Picture(10, 10, SKEncodedImageFormat.Jpeg), 5 * 1024 * 1024 + 1), "The file must not be larger than 5 MB.")
        ];
        foreach (var (content, message) in wrong)
        {
            await (await admin.UploadAsync(page + "/edit", page + "/edit", [.. fields.Where(f => f.Name != "Input.FirstName"), ("Input.FirstName", "Changed")],
                ("Input.Photo", "me.jpg", content))).ShouldShowAsync(message);
        }

        // The student was not changed halfway.
        var student = await app.InInstitutionAsync("AAA", db => db.Students.SingleAsync());
        Assert.Equal(("Asha", before), (student.FirstName, student.PhotoFileId));
    }

    [Fact]
    public async Task Document_is_private_and_a_disguised_file_is_refused()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var stranger = await app.SchoolAsync("BBB");
        var page = await StudentWithTypesAsync(app, admin);
        var clerk = await ClerkAsync(app, admin);
        var pdf = Padded("%PDF-1.7\n"u8.ToArray(), 2 * 1024 * 1024);
        await clerk.UploadAsync(page, page + "/documents", [("documentType", "Income certificate")], ("file", "आय दाखला.pdf", pdf));
        var html = await clerk.ReadAsync(page);
        Assert.Contains("आय दाखला.pdf", html);
        Assert.Contains("User clerk", html);

        var id = await app.InInstitutionAsync("AAA", db => db.StudentDocuments.Select(d => d.Id).SingleAsync());
        var url = $"{page}/documents/{id}";
        var file = await clerk.GetAsync(url);
        Assert.Equal(pdf, await file.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/pdf", file.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", file.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(file.Headers.CacheControl!.NoStore);

        (await app.NewBrowser().GetAsync(url)).ShouldRedirectTo("/login");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.UploadAsync("/students", page + "/documents", [("documentType", "Income certificate")], ("file", "a.pdf", pdf))).StatusCode);
        var own = "/students/" + await app.AdmitAsync(stranger, "BBB", "Usha");
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{own}/documents/{id}")).StatusCode);

        (byte[], string, string)[] wrong =
        [
            ("MZ this is a program"u8.ToArray(), "Income certificate", "Choose a PDF, JPG or PNG file."),
            (Padded("%PDF-1.7\n"u8.ToArray(), 5 * 1024 * 1024 + 1), "Income certificate", "The file must not be larger than 5 MB."),
            (pdf, "Not on the list", "Choose the type of the document.")
        ];
        foreach (var (content, type, message) in wrong)
        {
            await clerk.UploadAsync(page, page + "/documents", [("documentType", type)], ("file", "certificate.pdf", content));
            Assert.Contains(message, await clerk.ReadAsync(page));
        }

        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.StoredFiles.CountAsync()));
        Assert.Single(Directory.GetFiles(app.Files, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Checklist_follows_programme_and_category_and_does_not_stop_the_admission()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.PostAsync("/setup/lists/Category", "/setup/lists/Category", ("New.Values", "Open\nSC"));
        await admin.PostAsync("/setup/lists/DocumentType", "/setup/lists/DocumentType", ("New.Values", "Birth certificate\nCaste certificate\nMark sheet"));
        var programme = await app.InInstitutionAsync("AAA", db => db.Programmes.SingleAsync());
        await app.InInstitutionAsync("AAA", db =>
        {
            db.Programmes.Add(new Programme { Name = "Other", Code = "OTH", TermPatternId = programme.TermPatternId });
            return db.SaveChangesAsync();
        });
        var other = await app.InInstitutionAsync("AAA", db => db.Programmes.SingleAsync(p => p.Code == "OTH"));
        const string setup = "/setup/required-documents";
        await admin.PostAsync(setup, setup, ("New.DocumentType", "Birth certificate"), ("New.ProgrammeId", programme.Id.ToString()));
        await admin.PostAsync(setup, setup, ("New.DocumentType", "Caste certificate"), ("New.Category", "SC"));
        await admin.PostAsync(setup, setup, ("New.DocumentType", "Mark sheet"), ("New.ProgrammeId", other.Id.ToString()));

        var reserved = "/students/" + await app.AdmitAsync(admin, "AAA", "Asha", ("Input.Category", "SC"));
        var open = "/students/" + await app.AdmitAsync(admin, "AAA", "Ravi", ("Input.Category", "Open"));
        Assert.Equal(["Birth certificate:Missing", "Caste certificate:Missing"], await ChecklistAsync(reserved));
        Assert.Equal(["Birth certificate:Missing"], await ChecklistAsync(open));

        await admin.UploadAsync(open, open + "/documents", [("documentType", "Birth certificate")], ("file", "a.pdf", "%PDF-1"u8.ToArray()));
        Assert.Equal(["Birth certificate:Not verified yet"], await ChecklistAsync(open));

        async Task<string[]> ChecklistAsync(string page) => Regex
            .Matches(await admin.ReadAsync(page), "<li>([^:<]+): <span class=\"badge[^>]*>([^<]+)</span>").Select(m => $"{m.Groups[1]}:{m.Groups[2]}").Order().ToArray();
    }

    [Fact]
    public async Task Replacing_a_verified_document_needs_a_new_check_and_keeps_the_earlier_file()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = await StudentWithTypesAsync(app, admin);
        await admin.UploadAsync(page, page + "/documents", [("documentType", "Income certificate")], ("file", "old.pdf", "%PDF-old"u8.ToArray()));
        var first = await app.InInstitutionAsync("AAA", db => db.StudentDocuments.SingleAsync());
        await admin.PostAsync(page, $"{page}/documents/{first.Id}/verify");
        Assert.Contains("Verified by AAA Admin", await admin.ReadAsync(page));

        // A refused file leaves the verified document in place.
        await admin.UploadAsync(page, $"{page}/documents/{first.Id}/replace", [], ("file", "new.pdf", "MZ"u8.ToArray()));
        Assert.Contains("Verified by AAA Admin", await admin.ReadAsync(page));
        await admin.UploadAsync(page, $"{page}/documents/{first.Id}/replace", [], ("file", "new.pdf", "%PDF-new"u8.ToArray()));

        var html = await admin.ReadAsync(page);
        Assert.DoesNotContain("Verified by AAA Admin", html);
        Assert.Contains("Earlier versions", html);
        var documents = await app.InInstitutionAsync("AAA", db => db.StudentDocuments.ToListAsync());
        var (earlier, current) = (documents.Single(d => d.Id == first.Id), documents.Single(d => d.Id != first.Id));
        Assert.NotNull(earlier.ReplacedUtc);
        Assert.NotNull(earlier.VerifiedUtc);
        Assert.Null(current.VerifiedUtc);
        Assert.Equal("%PDF-old", await (await admin.GetAsync($"{page}/documents/{earlier.Id}")).Content.ReadAsStringAsync());
        Assert.Equal("%PDF-new", await (await admin.GetAsync($"{page}/documents/{current.Id}")).Content.ReadAsStringAsync());

        // An earlier version cannot be verified or replaced again.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync(page, $"{page}/documents/{earlier.Id}/verify")).StatusCode);
    }

    [Fact]
    public async Task Student_of_another_institution_is_not_found()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var page = "/students/" + await app.AdmitAsync(admin, "AAA", "Asha", ("Input.IdentityNumber", "123456789012"));
        var stranger = await app.SchoolAsync("BBB");
        foreach (var url in new[] { page, page + "/edit", page + "/history", page + "/photo", page + "/signature" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        }

        foreach (var url in new[] { page + "/identity-number", page + "/cancel" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/students", url, ("Reason", "x"))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync("/students", page + "/edit", await app.StudentFieldsAsync("BBB", "Changed"))).StatusCode);
        Assert.Contains("Students found: 0", await stranger.ReadAsync("/students?year=all"));

        // Nor can a student be put into the year or level of another institution.
        var foreign = await app.StudentFieldsAsync("AAA", "Usha");
        await (await stranger.PostAsync("/students/create", "/students/create", foreign)).ShouldShowAsync("Choose a value for Level from the list.");
        Assert.Equal(0, await app.InInstitutionAsync("BBB", db => db.Students.CountAsync()));
    }

    [Theory]
    [InlineData("Primary", "Class 1")]
    [InlineData("BSc", "First Year")]
    public async Task Complete_admission_from_start_to_finish(string programme, string level)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA", programme, level);
        var isCollege = programme == "BSc";
        await admin.PostAsync("/setup/lists/Category", "/setup/lists/Category", ("New.Values", "OBC"));
        await admin.PostAsync("/setup/lists/Relation", "/setup/lists/Relation", ("New.Values", "Mother\nFather"));
        await admin.PostAsync("/setup/lists/SocialReservation", "/setup/lists/SocialReservation", ("New.Values", "Sports"));
        await admin.PostAsync("/setup/lists/DocumentType", "/setup/lists/DocumentType", ("New.Values", "Birth certificate"));
        await admin.PostAsync("/setup/admission-form", "/setup/extra-fields", ("New.Label", "Bus route"), ("New.Kind", "Text"));
        var bus = await app.InInstitutionAsync("AAA", db => db.CustomFields.Select(f => f.Id).SingleAsync());
        var clerk = await ClerkAsync(app, admin);
        List<(string, string)> fields =
        [
            ("Input.MiddleName", "Suresh"), ("Input.LastName", "Patil"), ("Input.RegionalName", "आशा सुरेश पाटील"), ("Input.Mobile", "+91 98220 11111"),
            ("Input.IdentityNumber", "123456789012"), ("Input.Category", "OBC"), ("Input.Reservations", "Sports"), ($"Input.Extra[{bus}]", "Route 5"),
            ("Input.PermanentAddress.VillageOrCity", "Wai"), ("Input.PermanentAddress.PinCode", "412803"), ("Input.CurrentAddress.VillageOrCity", "Pune"),
            ("Input.Guardians[0].Name", "Sunita Patil"), ("Input.Guardians[0].Relation", "Mother"),
            ("Input.Guardians[1].Name", "Suresh Patil"), ("Input.Guardians[1].Relation", "Father"), ("Input.Guardians[1].AnnualIncome", "250000"),
            ("Input.MainContact", "1")
        ];
        if (isCollege)
        {
            fields.AddRange(
            [
                ("Input.DateOfBirth", "2008-04-05"),
                ("Input.PastEducation[0].Exam", "10th"), ("Input.PastEducation[0].PassingYear", "2024"), ("Input.PastEducation[0].Marks", "425.5"), ("Input.PastEducation[0].MaximumMarks", "500"),
                ("Input.PastEducation[1].Exam", "12th"), ("Input.PastEducation[1].PassingYear", "2026"), ("Input.PastEducation[1].Marks", "468"), ("Input.PastEducation[1].MaximumMarks", "600")
            ]);
        }

        var page = "/students/" + await app.AdmitAsync(clerk, "AAA", "Asha", [.. fields]);
        await clerk.UploadAsync(page, page + "/documents", [("documentType", "Birth certificate")], ("file", "birth.pdf", "%PDF-1"u8.ToArray()));
        var document = await app.InInstitutionAsync("AAA", db => db.StudentDocuments.Select(d => d.Id).SingleAsync());
        await clerk.PostAsync(page, $"{page}/documents/{document}/verify");

        var html = await clerk.ReadAsync(page);
        List<string> expected =
        [
            "Asha Suresh Patil", "आशा सुरेश पाटील", $"{programme} – {level}", "2026-27", "+919822011111", "OBC", "Sports", "Route 5", "Wai", "412803", "Pune",
            "Sunita Patil", "Suresh Patil", "2,50,000", "Birth certificate", "Verified by User clerk"
        ];
        expected.AddRange(isCollege ? ["85.1%", "78%"] : []);
        Assert.All(expected, text => Assert.Contains(text, html));
        Assert.Equal(isCollege, html.Contains("Past education"));
        Assert.Equal("Suresh Patil", await app.InInstitutionAsync("AAA", db => db.StudentGuardians.Where(g => g.IsMainContact).Select(g => g.Name).SingleAsync()));

        // Everything is in the history, with the person who did it, and without the identity number.
        var history = await admin.ReadAsync(page + "/history");
        Assert.All(["User clerk", "Sunita Patil", "Wai", "OBC", "Birth certificate", "Route 5"], text => Assert.Contains(text, history));
        Assert.DoesNotContain("123456789012", history);

        // Saving the form again as it is changes nothing.
        var before = await app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync());
        var form = FieldsOf(await clerk.ReadAsync(page + "/edit"));
        Assert.All(["Sunita Patil", "Wai", "Route 5", "Sports", "Father"], text => Assert.Contains(form, f => f.Value == text));
        (await clerk.PostAsync(page + "/edit", page + "/edit", form)).ShouldRedirectTo(page);
        Assert.Equal(before, await app.InInstitutionAsync("AAA", db => db.AuditEntries.CountAsync()));
    }

    // What a browser would send for the form without any change.
    private static (string Name, string Value)[] FieldsOf(string html)
    {
        var fields = new List<(string, string)>();
        foreach (Match input in Regex.Matches(html, "<input[^>]*name=\"(Input\\.[^\"]+)\"[^>]*>"))
        {
            var isTicked = !Regex.IsMatch(input.Value, "type=\"(checkbox|radio)\"") || input.Value.Contains("checked");
            if (isTicked && !input.Value.Contains("type=\"file\"")) fields.Add((input.Groups[1].Value, Regex.Match(input.Value, "value=\"([^\"]*)\"").Groups[1].Value));
        }

        foreach (Match select in Regex.Matches(html, "<select[^>]*name=\"(Input\\.[^\"]+)\".*?</select>", RegexOptions.Singleline))
        {
            var option = Regex.Matches(select.Value, "<option[^>]*>").FirstOrDefault(o => o.Value.Contains("selected"));
            fields.Add((select.Groups[1].Value, option is null ? "" : Regex.Match(option.Value, "value=\"([^\"]*)\"").Groups[1].Value));
        }

        return [.. fields];
    }

    private static async Task<Browser> ClerkAsync(TestApp app, Browser admin)
    {
        var response = await admin.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "clerk"), ("FullName", "User clerk"), ("Roles", "Staff"), ("Modules", "Students"));
        return await app.FirstSignInAsync("AAA", "clerk", await admin.ReadTemporaryPasswordAsync(response));
    }

    private static async Task<string> StudentWithTypesAsync(TestApp app, Browser admin)
    {
        await admin.PostAsync("/setup/lists/DocumentType", "/setup/lists/DocumentType", ("New.Values", "Income certificate"));
        return "/students/" + await app.AdmitAsync(admin, "AAA", "Asha");
    }

    private static byte[] Padded(byte[] content, int size)
    {
        Array.Resize(ref content, size);
        return content;
    }

    // The left half is red and the right half is blue.
    private static byte[] Picture(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Blue);
        canvas.DrawRect(0, 0, width / 2f, height, new SKPaint { Color = SKColors.Red });
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    // Adds the EXIF note "turn a quarter to the right".
    private static byte[] Turned(byte[] jpeg)
    {
        byte[] exif =
        [
            0xFF, 0xE1, 0, 34, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0
        ];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }
}
