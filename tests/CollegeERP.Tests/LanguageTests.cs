using System.Globalization;
using System.Net;
using CollegeERP.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace CollegeERP.Tests;

public static class LanguageSteps
{
    public static Task<HttpResponseMessage> ChooseAsync(this Browser browser, string culture, string page = "/login") =>
        browser.PostAsync(page, "/language", ("culture", culture), ("returnUrl", page));
}

public sealed class LanguageTests
{
    private const string Switcher = "action=\"/language\"";

    [Theory]
    [InlineData(null, "en")]
    [InlineData("c=en-IN|uic=en", "en")]
    [InlineData("c=en-IN|uic=hi", "hi")]
    [InlineData("c=en-IN|uic=mr", "mr")]
    [InlineData("c=fr-FR|uic=fr", "en")]
    [InlineData("garbage", "en")]
    public async Task Saved_choice_sets_the_language_but_not_the_number_format(string? cookie, string expected)
    {
        using var app = await TestApp.StartAsync();
        (string Language, string Amount, string Date) seen = default;
        var pipeline = new ApplicationBuilder(app.Services);
        pipeline.UseRequestLocalization();
        pipeline.Run(_ =>
        {
            seen = (CultureInfo.CurrentUICulture.Name, 100000m.ToString("N2"), new DateTime(2026, 12, 24).ToString("dd MMM yyyy"));
            return Task.CompletedTask;
        });
        var context = new DefaultHttpContext { RequestServices = app.Services };
        context.Request.Headers.AcceptLanguage = "mr";
        if (cookie is not null)
        {
            context.Request.Headers.Cookie = $"{CookieRequestCultureProvider.DefaultCookieName}={Uri.EscapeDataString(cookie)}";
        }

        await pipeline.Build()(context);
        Assert.Equal((expected, "1,00,000.00", "24 Dec 2026"), seen);
    }

    [Fact]
    public async Task Choice_is_saved_for_a_year_and_returns_to_the_page()
    {
        using var app = await TestApp.StartAsync();
        var response = await app.NewBrowser().ChooseAsync("mr");
        Assert.Equal("/login", response.Headers.Location?.OriginalString);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(CookieRequestCultureProvider.DefaultCookieName));
        Assert.Contains("uic%3Dmr", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=lax", cookie);
        var expires = DateTimeOffset.Parse(cookie.Split("expires=")[1].Split(';')[0], CultureInfo.InvariantCulture);
        Assert.InRange(expires, DateTimeOffset.UtcNow.AddDays(360), DateTimeOffset.UtcNow.AddDays(367));
    }

    [Fact]
    public async Task Unsupported_language_changes_nothing()
    {
        using var app = await TestApp.StartAsync();
        var browser = app.NewBrowser();
        await browser.ChooseAsync("hi");
        await browser.ChooseAsync("fr");
        Assert.Contains("<html lang=\"hi\">", await browser.ReadAsync("/login"));
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    public async Task Never_returns_to_another_site(string returnUrl)
    {
        using var app = await TestApp.StartAsync();
        var response = await app.NewBrowser().PostAsync("/login", "/language", ("culture", "hi"), ("returnUrl", returnUrl));
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Change_without_the_form_token_is_refused()
    {
        using var app = await TestApp.StartAsync();
        var response = await app.CreateClient().PostAsync("/language",
            new FormUrlEncodedContent([KeyValuePair.Create("culture", "hi")]));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(CookieRequestCultureProvider.DefaultCookieName));
    }

    [Fact]
    public async Task Temporary_password_page_can_change_language_but_must_still_be_completed()
    {
        using var app = await TestApp.StartAsync();
        var temporary = await app.CreateInstitutionAsync("AAA");
        var browser = app.NewBrowser();
        await browser.LoginAsync("AAA", "office", temporary);
        var response = await browser.ChooseAsync("mr", "/account/change-password");
        Assert.Equal("/account/change-password", response.Headers.Location?.OriginalString);
        Assert.Contains("पासवर्ड बदला", await browser.ReadAsync("/account/change-password"));
        (await browser.GetAsync("/institution/users")).ShouldRedirectTo("/account/change-password");
    }

    [Fact]
    public async Task Choice_lasts_through_sign_in_and_sign_out()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        var browser = app.NewBrowser();
        await browser.ChooseAsync("hi");
        await browser.LoginAsync("AAA", "office", TestApp.Password);
        Assert.Contains("<html lang=\"hi\">", await browser.ReadAsync("/"));
        await browser.PostAsync("/", "/account/logout");
        Assert.Contains("<html lang=\"hi\">", await browser.ReadAsync("/login"));
    }

    [Fact]
    public async Task Switcher_is_shown_except_where_switching_would_lose_the_page()
    {
        using var app = await TestApp.StartAsync();
        foreach (var page in new[] { "/login", "/admin/login" })
        {
            var html = await app.NewBrowser().ReadAsync(page);
            Assert.Contains(Switcher, html);
            Assert.All(SupportedLanguages.All, l => Assert.Contains(l.NativeName, html));
            Assert.Contains("<label for=\"language\"", html);
        }

        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.ChooseAsync("mr");
        Assert.Contains(Switcher, await admin.ReadAsync("/institution/users"));

        await admin.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "clerk"), ("FullName", "Clerk"), ("Roles", "Staff"));
        var details = await admin.ReadAsync("/credentials");
        Assert.Contains("तात्पुरता पासवर्ड", details);
        Assert.DoesNotContain(Switcher, details);

        var missing = await admin.GetAsync("/no-such-page");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.DoesNotContain(Switcher, await missing.Content.ReadAsStringAsync());
    }
}
