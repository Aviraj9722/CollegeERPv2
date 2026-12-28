using System.Net;
using System.Text.RegularExpressions;
using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CollegeERP.Tests;

public sealed class MovableClock : TimeProvider
{
    public TimeSpan Offset { get; set; }
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}

// The real application on a private in-memory database, used through its pages like a browser would.
public sealed class TestApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "owner@example.com";
    public const string Password = "a good password";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    // Created with the first upload.
    public string Files { get; } = Path.Combine(Path.GetTempPath(), "CollegeERP.Tests", Guid.NewGuid().ToString("N"));

    public MovableClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "replaced below");
        builder.UseSetting(IdentityNumberProtector.Setting, Convert.ToBase64String(new byte[32]));
        builder.UseSetting(FileStorageFolder.Setting, Files);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public static async Task<TestApp> StartAsync()
    {
        var app = new TestApp();
        await app.WithDbAsync(db => db.Database.EnsureCreatedAsync());
        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var admin = new AppUser { UserName = AdminEmail, Email = AdminEmail, FullName = "Owner" };
        Assert.True((await users.CreateAsync(admin, Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(admin, RoleNames.PlatformAdmin)).Succeeded);
        return app;
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    // The records of one institution, as its users see them.
    public async Task<T> InInstitutionAsync<T>(string code, Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var id = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Institutions.Where(i => i.Code == code).Select(i => i.Id).SingleAsync();
        var current = new FixedInstitution(id);
        await using var db = new AppDbContext(scope.ServiceProvider.GetRequiredService<DbContextOptions<AppDbContext>>(), current, current);
        return await action(db);
    }

    // An institution with the Students module, the year 2026-27, and one programme with one level. Returns its administrator.
    public async Task<Browser> SchoolAsync(string code, string programme = "Primary", string level = "Class 1")
    {
        var admin = await InstitutionAdminAsync(code);
        await SetStudentsModuleAsync(code, true);
        await admin.PostAsync("/setup/years", "/setup/years", ("New.Name", "2026-27"), ("New.StartDate", "2026-06-01"), ("New.EndDate", "2027-05-31"));
        await admin.PostAsync("/setup/programmes", "/setup/term-patterns", ("NewPattern.Name", "Annual"), ("NewPattern.TermCount", "1"));
        var pattern = await InInstitutionAsync(code, db => db.TermPatterns.Select(p => p.Id).SingleAsync());
        await admin.PostAsync("/setup/programmes", "/setup/programmes",
            ("NewProgramme.Name", programme), ("NewProgramme.Code", "P1"), ("NewProgramme.TermPatternId", pattern.ToString()));
        var id = await InInstitutionAsync(code, db => db.Programmes.Select(p => p.Id).SingleAsync());
        await admin.PostAsync($"/setup/programmes/{id}", $"/setup/programmes/{id}/levels", ("NewLevel.Name", level), ("NewLevel.Order", "1"));
        return admin;
    }

    public async Task SetStudentsModuleAsync(string code, bool enabled)
    {
        var id = await WithDbAsync(db => db.Institutions.Where(i => i.Code == code).Select(i => i.Id).SingleAsync());
        var owner = await PlatformAdminAsync();
        var page = $"/admin/institutions/{id}";
        (await owner.PostAsync(page, page + "/modules", enabled ? [("enabled", "Students")] : [])).ShouldRedirectTo(page);
    }

    // The fields every submission needs, for the only year and level of the institution.
    public Task<(string Name, string Value)[]> StudentFieldsAsync(string code, string firstName, params (string Name, string Value)[] more) =>
        InInstitutionAsync(code, async db => new[]
        {
            ("Input.FirstName", firstName), ("Input.DateOfBirth", "2020-04-05"), ("Input.Gender", "Female"),
            ("Input.AdmissionYearId", (await db.AcademicYears.SingleAsync(y => y.IsCurrent)).Id.ToString()),
            ("Input.LevelId", more.Any(m => m.Name == "Input.LevelId") ? "" : (await db.Levels.SingleAsync()).Id.ToString())
        }.Where(f => more.All(m => m.Name != f.Item1)).Concat(more).ToArray());

    // Submits a complete admission and returns the ID of the student.
    public async Task<string> AdmitAsync(Browser browser, string code, string firstName, params (string Name, string Value)[] more)
    {
        var fields = await StudentFieldsAsync(code, firstName, more);
        var response = await browser.PostAsync("/students/create", "/students/create", [.. fields, ("send", "true")]);
        response.ShouldRedirectTo("/students/");
        return response.Headers.Location!.OriginalString.Split('/')[2];
    }

    public Browser NewBrowser() => new(CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));

    public async Task<Browser> PlatformAdminAsync()
    {
        var browser = NewBrowser();
        await browser.PostAsync("/admin/login", "/admin/login", ("Email", AdminEmail), ("Password", Password));
        return browser;
    }

    // Creates an institution and returns its administrator's temporary password.
    public async Task<string> CreateInstitutionAsync(string code, string adminLogin = "office")
    {
        var owner = await PlatformAdminAsync();
        var response = await owner.PostAsync("/admin/institutions/create", "/admin/institutions/create",
            ("Code", code), ("Name", code + " School"), ("Type", "School"),
            ("AdminFullName", code + " Admin"), ("AdminLoginName", adminLogin));
        return await owner.ReadTemporaryPasswordAsync(response);
    }

    // Signs in with a temporary password and replaces it with Password.
    public async Task<Browser> FirstSignInAsync(string code, string login, string temporaryPassword)
    {
        var browser = NewBrowser();
        await browser.LoginAsync(code, login, temporaryPassword);
        var response = await browser.PostAsync("/account/change-password", "/account/change-password",
            ("CurrentPassword", temporaryPassword), ("NewPassword", Password), ("ConfirmPassword", Password));
        Assert.Equal("/", response.Headers.Location?.OriginalString);
        return browser;
    }

    public async Task<Browser> InstitutionAdminAsync(string code) =>
        await FirstSignInAsync(code, "office", await CreateInstitutionAsync(code));

    public Task<string> UserIdAsync(string code, string login) =>
        WithDbAsync(db => db.Users.Where(u => u.Institution!.Code == code && u.LoginName == login).Select(u => u.Id).SingleAsync());

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
        if (Directory.Exists(Files))
        {
            Directory.Delete(Files, true);
        }
    }
}

public sealed class Browser(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync(string path) => client.GetAsync(path);

    public async Task<string> ReadAsync(string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    // Opens formPage for its anti-forgery token, then posts to path.
    public async Task<HttpResponseMessage> PostAsync(string formPage, string path, params (string Name, string Value)[] fields)
    {
        var html = await ReadAsync(formPage);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var form = fields.Append(("__RequestVerificationToken", token)).Select(f => KeyValuePair.Create(f.Item1, f.Item2));
        return await client.PostAsync(path, new FormUrlEncodedContent(form));
    }

    // The same with files, like a form with a file box.
    public async Task<HttpResponseMessage> UploadAsync(
        string formPage, string path, (string Name, string Value)[] fields, params (string Name, string FileName, byte[] Content)[] files)
    {
        var token = Regex.Match(await ReadAsync(formPage), "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        foreach (var (name, fileName, content) in files)
        {
            form.Add(new ByteArrayContent(content), name, fileName);
        }

        return await client.PostAsync(path, form);
    }

    public Task<HttpResponseMessage> LoginAsync(string code, string login, string password) =>
        PostAsync("/login", "/login", ("InstitutionCode", code), ("LoginName", login), ("Password", password));

    public async Task<string> AddUserAsync(string login, params string[] roles)
    {
        var fields = roles.Select(role => ("Roles", role)).Append(("LoginName", login)).Append(("FullName", "User " + login));
        var response = await PostAsync("/institution/users/create", "/institution/users/create", fields.ToArray());
        return await ReadTemporaryPasswordAsync(response);
    }

    public async Task<string> ReadTemporaryPasswordAsync(HttpResponseMessage response)
    {
        Assert.Equal("/credentials", response.Headers.Location?.OriginalString);
        return Regex.Match(await ReadAsync("/credentials"), "id=\"temporary-password\">([^<]+)<").Groups[1].Value;
    }
}

public static class ResponseAssertions
{
    public static void ShouldRedirectTo(this HttpResponseMessage response, string start)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.StartsWith(start, location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString);
    }

    public static async Task ShouldShowAsync(this HttpResponseMessage response, string text)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(text, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }
}
