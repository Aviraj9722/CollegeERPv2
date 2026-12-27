using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class ModuleTests
{
    [Fact]
    public async Task New_institution_has_every_module_off()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        (await admin.GetAsync("/students")).ShouldRedirectTo("/access-denied");
        Assert.DoesNotContain("href=\"/students\"", await admin.ReadAsync("/"));
        Assert.DoesNotContain("name=\"Modules\"", await admin.ReadAsync("/institution/users/create"));

        await app.SetStudentsModuleAsync("AAA", true);
        Assert.Contains("href=\"/students\"", await admin.ReadAsync("/"));
        await admin.ReadAsync("/students");
    }

    [Fact]
    public async Task Module_that_is_not_built_cannot_be_switched_on()
    {
        using var app = await TestApp.StartAsync();
        await app.CreateInstitutionAsync("AAA");
        var id = await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync());
        var owner = await app.PlatformAdminAsync();
        var page = $"/admin/institutions/{id}";
        await owner.PostAsync(page, page + "/modules", ("enabled", "Library"));
        Assert.Contains("This module is not available yet.", await owner.ReadAsync(page));
        Assert.Equal(0, await app.WithDbAsync(db => db.InstitutionModules.CountAsync()));
    }

    [Fact]
    public async Task Only_the_platform_admin_switches_modules()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var id = await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync());
        (await admin.PostAsync("/", $"/admin/institutions/{id}/modules", ("enabled", "Students"))).ShouldRedirectTo("/access-denied");
        Assert.Equal(0, await app.WithDbAsync(db => db.InstitutionModules.CountAsync()));
    }

    [Fact]
    public async Task Staff_need_a_tick_and_lose_the_module_when_the_institution_does()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        var password = await admin.AddUserAsync("clerk", "Staff");
        var clerk = await app.FirstSignInAsync("AAA", "clerk", password);
        (await clerk.GetAsync("/students")).ShouldRedirectTo("/access-denied");
        Assert.DoesNotContain("href=\"/students\"", await clerk.ReadAsync("/"));

        var id = await app.UserIdAsync("AAA", "clerk");
        var page = $"/institution/users/{id}";
        await admin.PostAsync(page, page, ("Input.FullName", "Clerk"), ("Input.Roles", "Staff"), ("Input.Modules", "Students"));
        await clerk.ReadAsync("/students");
        Assert.Contains("href=\"/students\"", await clerk.ReadAsync("/"));

        // Off and on again: the tick is still there, also after the user was saved in between.
        await app.SetStudentsModuleAsync("AAA", false);
        (await clerk.GetAsync("/students")).ShouldRedirectTo("/access-denied");
        (await admin.GetAsync("/students")).ShouldRedirectTo("/access-denied");
        await admin.PostAsync(page, page, ("Input.FullName", "Clerk"), ("Input.Roles", "Staff"));
        await app.SetStudentsModuleAsync("AAA", true);
        await clerk.ReadAsync("/students");

        // The changes are in the histories of the user and the institution.
        Assert.Contains("Modules: Students", await admin.ReadAsync(page + "/history"));
        Assert.Contains("Modules: Students", await admin.ReadAsync("/institution/profile/history"));
    }

    [Fact]
    public async Task Tampered_request_cannot_tick_a_module_the_institution_does_not_have()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        foreach (var module in new[] { "Students", "Library" })
        {
            var response = await admin.PostAsync("/institution/users/create", "/institution/users/create",
                ("LoginName", "clerk"), ("FullName", "Clerk"), ("Roles", "Staff"), ("Modules", module));
            await response.ShouldShowAsync("Choose modules from the list.");
        }

        Assert.Equal(0, await app.InInstitutionAsync("AAA", db => db.UserModules.CountAsync()));
    }

    [Fact]
    public async Task Accountant_sees_only_the_list_and_nothing_private()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.PostAsync("/setup/lists/Category", "/setup/lists/Category", ("New.Values", "Secret category"));
        var student = await app.AdmitAsync(admin, "AAA", "Asha", ("Input.Mobile", "98220 11111"), ("Input.Category", "Secret category"));
        var accountant = await app.FirstSignInAsync("AAA", "money", await admin.AddUserAsync("money", "Accountant"));

        // The filter must not give the category away either.
        foreach (var page in new[] { "/students?q=ash", "/students?category=Nothing" })
        {
            var list = await accountant.ReadAsync(page);
            Assert.Contains("Asha", list);
            Assert.Contains("9822011111", list);
            Assert.DoesNotContain("Secret category", list);
        }

        foreach (var page in new[] { $"/students/{student}", $"/students/{student}/edit", $"/students/{student}/photo", "/students/create" })
        {
            (await accountant.GetAsync(page)).ShouldRedirectTo("/access-denied");
        }

        var fields = await app.StudentFieldsAsync("AAA", "Changed");
        (await accountant.PostAsync("/students", $"/students/{student}/edit", fields)).ShouldRedirectTo("/access-denied");
        Assert.Equal("Asha", await app.InInstitutionAsync("AAA", db => db.Students.Select(s => s.FirstName).SingleAsync()));
    }

    [Fact]
    public async Task Platform_admin_cannot_open_a_student()
    {
        using var app = await TestApp.StartAsync();
        var student = await app.AdmitAsync(await app.SchoolAsync("AAA"), "AAA", "Asha");
        var owner = await app.PlatformAdminAsync();
        (await owner.GetAsync($"/students/{student}")).ShouldRedirectTo("/access-denied");
        (await owner.GetAsync("/students")).ShouldRedirectTo("/access-denied");
        Assert.Equal(HttpStatusCode.Redirect, (await owner.GetAsync("/setup")).StatusCode);
    }
}
