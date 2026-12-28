using System.Net;
using CollegeERP.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CollegeERP.Tests;

public sealed class SignInTests
{
    private const string Failed = "Sign-in failed.";

    [Theory]
    [InlineData("NONE", "office", TestApp.Password)]
    [InlineData("AAA", "nobody", TestApp.Password)]
    [InlineData("AAA", "office", "wrong password")]
    public async Task Any_wrong_value_gives_the_same_message(string code, string login, string password)
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        await (await app.NewBrowser().LoginAsync(code, login, password)).ShouldShowAsync(Failed);
    }

    [Fact]
    public async Task Code_and_login_name_ignore_letter_case()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        (await app.NewBrowser().LoginAsync("aaa", "OFFICE", TestApp.Password)).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task Sign_in_never_redirects_to_another_site()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        var response = await app.NewBrowser().PostAsync("/login", "/login", ("InstitutionCode", "AAA"),
            ("LoginName", "office"), ("Password", TestApp.Password), ("ReturnUrl", "https://evil.example"));
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Each_sign_in_page_accepts_only_its_own_accounts()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        var userName = await app.WithDbAsync(db => db.Users.Where(u => u.LoginName == "office").Select(u => u.UserName).SingleAsync());
        await (await app.NewBrowser().LoginAsync("AAA", TestApp.AdminEmail, TestApp.Password)).ShouldShowAsync(Failed);
        var response = await app.NewBrowser().PostAsync("/admin/login", "/admin/login",
            ("Email", userName!), ("Password", TestApp.Password));
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Temporary_password_must_be_changed_first()
    {
        using var app = await TestApp.StartAsync();
        var temporary = await app.CreateInstitutionAsync("AAA");
        var browser = app.NewBrowser();
        await browser.LoginAsync("AAA", "office", temporary);
        (await browser.GetAsync("/institution/users")).ShouldRedirectTo("/account/change-password");

        Task<HttpResponseMessage> Change(string password) => browser.PostAsync("/account/change-password",
            "/account/change-password", ("CurrentPassword", temporary), ("NewPassword", password), ("ConfirmPassword", password));
        await (await Change("short1")).ShouldShowAsync("at least 8 characters");
        await (await Change(temporary)).ShouldShowAsync("differs from the current one");
        (await browser.GetAsync("/")).ShouldRedirectTo("/account/change-password");
        (await Change(TestApp.Password)).ShouldRedirectTo("/");
        await browser.ReadAsync("/institution/users");
    }

    [Fact]
    public async Task Password_cannot_be_the_login_name()
    {
        using var app = await TestApp.StartAsync();
        var temporary = await app.CreateInstitutionAsync("AAA", "headmaster");
        var browser = app.NewBrowser();
        await browser.LoginAsync("AAA", "headmaster", temporary);
        var response = await browser.PostAsync("/account/change-password", "/account/change-password",
            ("CurrentPassword", temporary), ("NewPassword", "HeadMaster"), ("ConfirmPassword", "HeadMaster"));
        await response.ShouldShowAsync("cannot be the same as the login name");
    }

    [Fact]
    public async Task Account_locks_after_five_failures_and_unlocks_after_fifteen_minutes()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        for (var i = 0; i < 5; i++)
        {
            await app.NewBrowser().LoginAsync("AAA", "office", "wrong password");
        }

        await (await app.NewBrowser().LoginAsync("AAA", "office", TestApp.Password)).ShouldShowAsync(Failed);

        var user = await app.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.LoginName == "office"));
        Assert.InRange(user.LockoutEnd!.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
        DateTimeOffset? past = DateTimeOffset.UtcNow.AddSeconds(-1);
        await app.WithDbAsync(db => db.Users.Where(u => u.LoginName == "office")
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, past)));
        (await app.NewBrowser().LoginAsync("AAA", "office", TestApp.Password)).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task Thirty_first_attempt_in_a_minute_from_one_address_is_refused()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        await using var server = app.WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, AddressFromHeader>()));
        Browser From(string address)
        {
            var client = server.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            client.DefaultRequestHeaders.Add(AddressFromHeader.Name, address);
            return new Browser(client);
        }

        Task<int> FailuresAsync() => app.WithDbAsync(db => db.Users.Where(u => u.LoginName == "office").Select(u => u.AccessFailedCount).SingleAsync());

        // Many accounts, and both pages.
        var guesser = From("10.0.0.1");
        for (var i = 0; i < 15; i++)
        {
            await (await guesser.LoginAsync("AAA", "user" + i, "Password1")).ShouldShowAsync(Failed);
            await (await guesser.PostAsync("/admin/login", "/admin/login", ("Email", $"a{i}@example.com"), ("Password", "Password1"))).ShouldShowAsync(Failed);
        }

        foreach (var (language, message) in new[]
        {
            ("en", "There were too many sign-in attempts from this network. Wait one minute and try again."),
            ("hi", "एक मिनट रुककर फिर से कोशिश करें।"), ("mr", "एक मिनिट थांबून पुन्हा प्रयत्न करा.")
        })
        {
            await guesser.ChooseAsync(language);
            var refused = await guesser.LoginAsync("AAA", "office", "wrong password");
            Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
            Assert.Contains(message, WebUtility.HtmlDecode(await refused.Content.ReadAsStringAsync()));
        }

        // The password was not checked: a wrong one is not counted, and the right one does not help.
        Assert.Equal(0, await FailuresAsync());
        Assert.Equal(HttpStatusCode.TooManyRequests, (await guesser.LoginAsync("AAA", "office", TestApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await guesser.PostAsync("/admin/login", "/admin/login", ("Email", TestApp.AdminEmail), ("Password", TestApp.Password))).StatusCode);

        (await From("10.0.0.2").LoginAsync("AAA", "office", TestApp.Password)).ShouldRedirectTo("/");
    }

    // The test server has no network, so a header stands in for the address.
    private sealed class AddressFromHeader : IStartupFilter
    {
        public const string Name = "Test-Address";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[Name].ToString());
                return following();
            });
            next(app);
        };
    }

    [Fact]
    public async Task Session_ends_after_thirty_idle_minutes()
    {
        using var app = await TestApp.StartAsync();
        var browser = await app.InstitutionAdminAsync("AAA");
        app.Clock.Offset = TimeSpan.FromMinutes(20);
        await browser.ReadAsync("/");
        app.Clock.Offset = TimeSpan.FromMinutes(45);
        await browser.ReadAsync("/");
        app.Clock.Offset = TimeSpan.FromMinutes(76);
        (await browser.GetAsync("/")).ShouldRedirectTo("/login");
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        using var app = await TestApp.StartAsync();
        var browser = await app.InstitutionAdminAsync("AAA");
        (await browser.PostAsync("/", "/account/logout")).ShouldRedirectTo("/login");
        (await browser.GetAsync("/")).ShouldRedirectTo("/login");
    }
}
