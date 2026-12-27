using System.Net;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class InstitutionTests
{
    [Fact]
    public async Task Code_can_be_used_only_once()
    {
        using var app = await TestApp.StartAsync();
        await app.CreateInstitutionAsync("AAA");
        var owner = await app.PlatformAdminAsync();
        var response = await owner.PostAsync("/admin/institutions/create", "/admin/institutions/create",
            ("Code", "aaa"), ("Name", "Other"), ("Type", "College"), ("AdminFullName", "Other"), ("AdminLoginName", "other"));
        await response.ShouldShowAsync("The code AAA is already taken.");
        Assert.Equal(1, await app.WithDbAsync(db => db.Institutions.CountAsync()));
        Assert.Equal(2, await app.WithDbAsync(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task Suspending_stops_signed_in_users_and_reactivating_restores_them()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var owner = await app.PlatformAdminAsync();
        var id = await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync());

        await owner.PostAsync("/admin/institutions", $"/admin/institutions/{id}/status", ("active", "false"));
        var refused = await admin.GetAsync("/institution/users");
        refused.ShouldRedirectTo("/login?suspended=true");
        await (await admin.GetAsync("/login?suspended=true")).ShouldShowAsync("Your institution is suspended.");
        await (await app.NewBrowser().LoginAsync("AAA", "office", TestApp.Password)).ShouldShowAsync("Sign-in failed.");

        await owner.PostAsync("/admin/institutions", $"/admin/institutions/{id}/status", ("active", "true"));
        (await app.NewBrowser().LoginAsync("AAA", "office", TestApp.Password)).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task Platform_admin_edits_details_and_resets_only_administrators()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        var owner = await app.PlatformAdminAsync();
        var page = $"/admin/institutions/{await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync())}";

        (await owner.PostAsync(page, page, ("Input.Name", "New name"), ("Input.Type", "College"))).ShouldRedirectTo("/admin/institutions");
        Assert.Contains("New name", await owner.ReadAsync("/admin/institutions"));

        var clerk = await app.UserIdAsync("AAA", "clerk");
        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.PostAsync(page, $"{page}/administrators/{clerk}/reset-password")).StatusCode);

        var office = await app.UserIdAsync("AAA", "office");
        var temporary = await owner.ReadTemporaryPasswordAsync(
            await owner.PostAsync(page, $"{page}/administrators/{office}/reset-password"));
        (await admin.GetAsync("/")).ShouldRedirectTo("/login");
        await (await app.NewBrowser().LoginAsync("AAA", "office", TestApp.Password)).ShouldShowAsync("Sign-in failed.");
        (await app.NewBrowser().LoginAsync("AAA", "office", temporary)).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task Administrator_edits_own_institution_profile()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await app.CreateInstitutionAsync("BBB");
        await admin.PostAsync("/institution/profile", "/institution/profile", ("Name", "आदर्श विद्यालय"), ("Address", "Pune"));
        Assert.Contains("आदर्श विद्यालय", await admin.ReadAsync("/institution/profile"));
        Assert.Equal("BBB School", await app.WithDbAsync(db => db.Institutions.Where(i => i.Code == "BBB").Select(i => i.Name).SingleAsync()));
    }
}
