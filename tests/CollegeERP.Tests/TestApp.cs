using System.Net;
using System.Text.RegularExpressions;
using CollegeERP.Data;
using CollegeERP.Models;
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

    public MovableClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "replaced below");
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
