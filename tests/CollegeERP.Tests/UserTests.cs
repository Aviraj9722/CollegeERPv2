using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class UserTests
{
    [Fact]
    public async Task Login_name_is_unique_within_one_institution_only()
    {
        using var app = await TestApp.StartAsync();
        var a = await app.InstitutionAdminAsync("AAA");
        var b = await app.InstitutionAdminAsync("BBB");
        await a.AddUserAsync("clerk", "Staff");
        await b.AddUserAsync("clerk", "Staff");
        var response = await a.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "CLERK"), ("FullName", "Second"), ("Roles", "Staff"));
        await response.ShouldShowAsync("already in use");
    }

    [Theory]
    [InlineData(RoleNames.PlatformAdmin)]
    [InlineData("Unknown")]
    public async Task Administrator_cannot_give_other_roles(string role)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var response = await admin.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "clerk"), ("FullName", "Clerk"), ("Roles", role));
        await response.ShouldShowAsync("Choose roles from the list.");
    }

    [Fact]
    public async Task Another_institutions_user_looks_missing_everywhere()
    {
        using var app = await TestApp.StartAsync();
        var a = await app.InstitutionAdminAsync("AAA");
        await app.InstitutionAdminAsync("BBB");
        var other = "/institution/users/" + await app.UserIdAsync("BBB", "office");

        Assert.DoesNotContain("BBB", await a.ReadAsync("/institution/users"));
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync(other)).StatusCode);
        foreach (var (path, fields) in new (string, (string, string)[])[]
        {
            (other, [("Input.FullName", "Changed"), ("Input.Roles", "Staff")]),
            (other + "/status", [("active", "false")]),
            (other + "/reset-password", [])
        })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await a.PostAsync("/institution/users", path, fields)).StatusCode);
        }

        (await app.NewBrowser().LoginAsync("BBB", "office", TestApp.Password)).ShouldRedirectTo("/");
    }

    [Theory]
    [InlineData(RoleNames.Staff)]
    [InlineData(RoleNames.Accountant)]
    public async Task Other_roles_cannot_open_administration_pages(string role)
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var user = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", role));
        foreach (var page in new[] { "/institution/users", "/institution/profile", "/admin/institutions" })
        {
            (await user.GetAsync(page)).ShouldRedirectTo("/access-denied");
        }

        (await admin.GetAsync("/admin/institutions")).ShouldRedirectTo("/access-denied");
        (await (await app.PlatformAdminAsync()).GetAsync("/institution/users")).ShouldRedirectTo("/access-denied");
        (await app.NewBrowser().GetAsync("/institution/users")).ShouldRedirectTo("/login");
    }

    [Fact]
    public async Task Role_change_applies_to_the_open_session()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var user = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Administrator", "Staff"));
        await user.ReadAsync("/institution/users");
        var page = "/institution/users/" + await app.UserIdAsync("AAA", "clerk");
        await admin.PostAsync(page, page, ("Input.FullName", "Clerk"), ("Input.Roles", "Staff"));
        (await user.GetAsync("/institution/users")).ShouldRedirectTo("/access-denied");
    }

    [Fact]
    public async Task Deactivated_user_is_stopped_at_once_and_can_be_reactivated()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var user = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        var status = $"/institution/users/{await app.UserIdAsync("AAA", "clerk")}/status";

        await admin.PostAsync("/institution/users", status, ("active", "false"));
        (await user.GetAsync("/")).ShouldRedirectTo("/login");
        await (await app.NewBrowser().LoginAsync("AAA", "clerk", TestApp.Password)).ShouldShowAsync("Sign-in failed.");

        await admin.PostAsync("/institution/users", status, ("active", "true"));
        (await app.NewBrowser().LoginAsync("AAA", "clerk", TestApp.Password)).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task Last_active_administrator_is_kept()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var page = "/institution/users/" + await app.UserIdAsync("AAA", "office");

        await admin.PostAsync("/institution/users", page + "/status", ("active", "false"));
        Assert.Contains("only active administrator", await admin.ReadAsync("/institution/users"));
        var demoted = await admin.PostAsync(page, page, ("Input.FullName", "Office"), ("Input.Roles", "Staff"));
        await demoted.ShouldShowAsync("only active administrator");

        await admin.AddUserAsync("second", "Administrator");
        (await admin.PostAsync(page, page, ("Input.FullName", "Office"), ("Input.Roles", "Staff"))).ShouldRedirectTo("/institution/users");
    }

    [Fact]
    public async Task Users_edit_their_own_contact_details_but_not_their_role()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var user = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        await user.PostAsync("/account/profile", "/account/profile",
            ("FullName", "Asha Patil"), ("PhoneNumber", "9876543210"), ("Roles", "Administrator"));
        Assert.Contains("9876543210", await user.ReadAsync("/account/profile"));
        (await user.GetAsync("/institution/users")).ShouldRedirectTo("/access-denied");
    }

    [Fact]
    public async Task Temporary_password_page_is_shown_once()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        (await admin.GetAsync("/credentials")).ShouldRedirectTo("/");
    }
}
