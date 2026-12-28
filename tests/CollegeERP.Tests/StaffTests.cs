using System.Net;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class StaffTests
{
    private const string List = "/institution/staff";

    [Fact]
    public async Task Staff_member_without_a_login_is_saved_listed_and_edited()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var users = await app.WithDbAsync(db => db.Users.CountAsync());
        var page = await AddAsync(admin, "आशा पाटील", ("EmployeeNo", "E1"), ("Designation", "Teacher"), ("Phone", "9876543210"));

        var html = await admin.ReadAsync(List);
        Assert.Contains("आशा पाटील", html);
        Assert.Contains("No login", html);
        Assert.Equal(users, await app.WithDbAsync(db => db.Users.CountAsync()));

        (await admin.PostAsync(page + "/edit", page + "/edit", ("Name", "Asha Patil"), ("EmployeeNo", "E1"), ("Designation", "Principal"))).ShouldRedirectTo(page);
        Assert.Contains("Principal", await admin.ReadAsync(page));
        var history = await admin.ReadAsync(page + "/history");
        Assert.Contains("Designation: Teacher", history);
        Assert.Contains("Designation: Principal", history);
        await (await admin.PostAsync(List + "/create", List + "/create", ("Name", ""))).ShouldShowAsync("The Full name field is required.");
    }

    [Fact]
    public async Task Login_and_employee_number_belong_to_one_person()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        await app.InstitutionAdminAsync("BBB");
        var clerk = await app.UserIdAsync("AAA", "clerk");
        var page = await AddAsync(admin, "Asha", ("EmployeeNo", "E1"), ("UserId", clerk));
        Assert.Contains("<dd class=\"col-sm-7\">clerk</dd>", await admin.ReadAsync(page));
        Assert.Contains("User: User clerk", await admin.ReadAsync(page + "/history"));

        // Her own values stay possible for her.
        (await admin.PostAsync(page + "/edit", page + "/edit", ("Name", "Asha"), ("EmployeeNo", "E1"), ("UserId", clerk))).ShouldRedirectTo(page);
        Task<HttpResponseMessage> Add(string field, string value) => admin.PostAsync(List + "/create", List + "/create", ("Name", "Usha"), (field, value));
        await (await Add("EmployeeNo", "E1")).ShouldShowAsync("The employee number E1 is already in use.");
        await (await Add("UserId", clerk)).ShouldShowAsync("Choose a login from the list.");
        await (await Add("UserId", await app.UserIdAsync("BBB", "office"))).ShouldShowAsync("Choose a login from the list.");
        Assert.DoesNotContain("BBB Admin", await admin.ReadAsync(List + "/create"));
        Assert.Equal(1, await app.InInstitutionAsync("AAA", db => db.StaffProfiles.CountAsync()));
    }

    [Fact]
    public async Task Another_institutions_profile_is_not_found()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var stranger = await app.InstitutionAdminAsync("BBB");
        var page = await AddAsync(admin, "Asha", ("EmployeeNo", "E1"));
        foreach (var path in new[] { page, page + "/edit", page + "/history" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(path)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync(List, page + "/edit", ("Name", "Changed"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.UploadAsync(List, page + "/documents", [("type", "Resume")], ("file", "a.pdf", "%PDF-1"u8.ToArray()))).StatusCode);
        Assert.DoesNotContain("Asha", await stranger.ReadAsync(List));
        // The same number is free in another institution.
        await AddAsync(stranger, "Usha", ("EmployeeNo", "E1"));
        Assert.Equal("Asha", await app.InInstitutionAsync("AAA", db => db.StaffProfiles.Select(s => s.Name).SingleAsync()));
    }

    [Fact]
    public async Task Only_administrators_open_staff_documents()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var stranger = await app.InstitutionAdminAsync("BBB");
        // Also the person the documents are about.
        var clerk = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff", "Accountant"));
        var page = await AddAsync(admin, "Asha", ("UserId", await app.UserIdAsync("AAA", "clerk")));
        var other = await AddAsync(admin, "Usha");
        var pdf = "%PDF-1.7 resume"u8.ToArray();
        await admin.UploadAsync(page, page + "/documents", [("type", "Resume")], ("file", "resume.pdf", pdf));
        await admin.UploadAsync(page, page + "/documents", [("type", "IdentityDocument")], ("file", "pan.pdf", pdf));

        var html = await admin.ReadAsync(page);
        Assert.Contains("resume.pdf", html);
        Assert.Contains("Identity document</a>", html);
        Assert.Contains("AAA Admin", html);
        var ids = await app.InInstitutionAsync("AAA", db => db.StaffDocuments.Select(d => d.Id).ToListAsync());
        Assert.Equal(2, ids.Count);
        foreach (var url in ids.Select(id => $"{page}/documents/{id}"))
        {
            var file = await admin.GetAsync(url);
            Assert.Equal(pdf, await file.Content.ReadAsByteArrayAsync());
            Assert.True(file.Headers.CacheControl!.NoStore);
            (await clerk.GetAsync(url)).ShouldRedirectTo("/access-denied");
            (await app.NewBrowser().GetAsync(url)).ShouldRedirectTo("/login");
            (await (await app.PlatformAdminAsync()).GetAsync(url)).ShouldRedirectTo("/access-denied");
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        }

        (await clerk.GetAsync(page)).ShouldRedirectTo("/access-denied");
        (await clerk.GetAsync(List)).ShouldRedirectTo("/access-denied");
        Assert.DoesNotContain(List, await clerk.ReadAsync("/"));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{other}/documents/{ids[0]}")).StatusCode);

        // A refused file leaves nothing behind.
        await admin.UploadAsync(page, page + "/documents", [("type", "Resume")], ("file", "resume.pdf", "MZ a program"u8.ToArray()));
        Assert.Contains("Choose a PDF, JPG or PNG file.", await admin.ReadAsync(page));
        await admin.UploadAsync(page, page + "/documents", [("type", "99")], ("file", "resume.pdf", pdf));
        Assert.Contains("Choose the type of the document.", await admin.ReadAsync(page));
        Assert.Equal(2, await app.InInstitutionAsync("AAA", db => db.StaffDocuments.CountAsync()));
    }

    [Fact]
    public async Task Staff_records_and_pictures_are_limited_to_their_institution()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        AppDbContext Open(Guid? institution)
        {
            var current = new FixedInstitution(institution);
            return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options, current, current);
        }

        var file = new StoredFile { FileName = "a.pdf", ContentType = "application/pdf" };
        await using (var db = Open(null))
        {
            await db.Database.EnsureCreatedAsync();
            db.Institutions.AddRange(new Institution { Id = a, Code = "AAA", Name = "A" }, new Institution { Id = b, Code = "BBB", Name = "B" });
            await db.SaveChangesAsync();
        }

        await InstitutionIsolation.VerifyAsync(Open, a, b, () => new StaffProfile { Name = "Asha" }, s => s.Name = "Usha");
        var staff = new StaffProfile { Name = "Asha" };
        await using (var db = Open(a))
        {
            db.AddRange(staff, file);
            await db.SaveChangesAsync();
        }

        await InstitutionIsolation.VerifyAsync(Open, a, b,
            () => new StaffDocument { StaffProfileId = staff.Id, FileId = file.Id }, d => d.Type = StaffDocumentType.Other);

        // The database itself refuses links to another institution.
        await using (var db = Open(b))
        {
            db.Add(new StaffDocument { StaffProfileId = staff.Id, FileId = file.Id });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = Open(b))
        {
            (await db.Institutions.SingleAsync(i => i.Id == b)).LogoFileId = file.Id;
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    private static async Task<string> AddAsync(Browser admin, string name, params (string Name, string Value)[] more)
    {
        var response = await admin.PostAsync(List + "/create", List + "/create", [("Name", name), .. more]);
        response.ShouldRedirectTo(List + "/");
        return response.Headers.Location!.OriginalString;
    }
}
