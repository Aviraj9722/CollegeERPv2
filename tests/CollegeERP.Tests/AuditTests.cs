using System.Net;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class AuditTests
{
    [Fact]
    public async Task User_changes_are_recorded_with_person_and_values()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        var id = await app.UserIdAsync("AAA", "clerk");
        var page = "/institution/users/" + id;
        await admin.PostAsync(page, page, ("Input.FullName", "आशा पाटील"), ("Input.PhoneNumber", "9876543210"), ("Input.Roles", "Accountant"));
        await admin.PostAsync("/institution/users", page + "/status", ("active", "false"));
        await admin.PostAsync("/institution/users", page + "/status", ("active", "true"));
        await admin.PostAsync("/institution/users", page + "/reset-password");

        var entries = await EntriesAsync(app, id);
        Assert.Equal(
            [
                AuditAction.Created, AuditAction.Updated, AuditAction.Updated, AuditAction.Updated, AuditAction.Updated,
                AuditAction.Deactivated, AuditAction.Activated, AuditAction.PasswordChanged
            ],
            entries.Select(e => e.Action));
        var office = await app.UserIdAsync("AAA", "office");
        Assert.All(entries, e => Assert.Equal(office, e.ActorId));
        Assert.All(entries, e => Assert.InRange(e.CreatedUtc, DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow));
        var edit = AuditTrail.Read(entries[2].Changes);
        Assert.Equal(new AuditChange("User clerk", "आशा पाटील"), edit["FullName"]);
        Assert.Equal(new AuditChange(null, "9876543210"), edit["PhoneNumber"]);
        Assert.Equal(new AuditChange("Staff", null), AuditTrail.Read(entries[3].Changes)["Roles"]);
        Assert.Equal(new AuditChange(null, "Accountant"), AuditTrail.Read(entries[4].Changes)["Roles"]);
    }

    [Fact]
    public async Task Institution_changes_are_recorded()
    {
        using var app = await TestApp.StartAsync();
        await app.CreateInstitutionAsync("AAA");
        var owner = await app.PlatformAdminAsync();
        var id = await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync());
        var page = $"/admin/institutions/{id}";
        await owner.PostAsync(page, page, ("Input.Name", "New name"), ("Input.Type", "College"));
        await owner.PostAsync("/admin/institutions", page + "/status", ("active", "false"));

        var entries = await EntriesAsync(app, id.ToString());
        Assert.Equal([AuditAction.Created, AuditAction.Updated, AuditAction.Deactivated], entries.Select(e => e.Action));
        Assert.All(entries, e => Assert.Equal(id, e.InstitutionId));
        Assert.Equal(new AuditChange("School", "College"), AuditTrail.Read(entries[1].Changes)["Type"]);
    }

    [Fact]
    public async Task Passwords_never_reach_the_audit_trail()
    {
        using var app = await TestApp.StartAsync();
        var temporary = await app.CreateInstitutionAsync("AAA");
        var firstHash = await app.WithDbAsync(db => db.Users.Where(u => u.LoginName == "office").Select(u => u.PasswordHash!).SingleAsync());
        await app.FirstSignInAsync("AAA", "office", temporary);

        var user = await app.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.LoginName == "office"));
        var all = await app.WithDbAsync(db => db.AuditEntries.IgnoreQueryFilters().ToListAsync());
        var change = Assert.Single(all, e => e.EntityId == user.Id && e.Action == AuditAction.PasswordChanged);
        Assert.Equal(user.Id, change.ActorId);
        Assert.Equal(new AuditChange(AuditTrail.Hidden, AuditTrail.Hidden), AuditTrail.Read(change.Changes)["PasswordHash"]);
        foreach (var secret in new[] { temporary, TestApp.Password, firstHash, user.PasswordHash!, user.SecurityStamp! })
        {
            Assert.All(all, e => Assert.DoesNotContain(secret, e.Changes));
        }
    }

    [Fact]
    public async Task Failed_sign_in_is_not_a_change()
    {
        using var app = await TestApp.StartAsync();
        await app.InstitutionAdminAsync("AAA");
        var before = await app.WithDbAsync(db => db.AuditEntries.IgnoreQueryFilters().CountAsync());
        await app.NewBrowser().LoginAsync("AAA", "office", "wrong password");
        Assert.Equal(before, await app.WithDbAsync(db => db.AuditEntries.IgnoreQueryFilters().CountAsync()));
    }

    [Fact]
    public async Task History_is_shown_newest_first_and_read_only()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        var page = "/institution/users/" + await app.UserIdAsync("AAA", "clerk");
        await admin.PostAsync(page, page, ("Input.FullName", "Second name"), ("Input.Roles", "Staff"));

        var html = await admin.ReadAsync(page + "/history");
        Assert.True(html.IndexOf("Second name", StringComparison.Ordinal) < html.IndexOf("<td>Created</td>", StringComparison.Ordinal));
        Assert.Contains("<td>AAA Admin</td>", html);
        var main = html.Split("<main")[1].Split("</main>")[0];
        Assert.DoesNotContain("<form", main);
        Assert.DoesNotContain("<input", main);

        await admin.PostAsync("/institution/profile", "/institution/profile", ("Name", "Third name"));
        Assert.Contains("New value", await admin.ReadAsync("/institution/profile/history"));
        Assert.Contains("Third name", await admin.ReadAsync("/institution/profile/history"));
    }

    [Fact]
    public async Task Another_institutions_history_is_not_found()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await app.InstitutionAdminAsync("BBB");
        var other = await app.UserIdAsync("BBB", "office");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/institution/users/{other}/history")).StatusCode);

        var clerk = await app.FirstSignInAsync("AAA", "clerk", await admin.AddUserAsync("clerk", "Staff"));
        (await clerk.GetAsync("/institution/profile/history")).ShouldRedirectTo("/access-denied");
    }

    [Fact]
    public async Task Every_recorded_field_has_a_label()
    {
        using var app = await TestApp.StartAsync();
        var fields = await app.WithDbAsync(db => Task.FromResult(db.Model.GetEntityTypes()
            .Where(t => t.ClrType == typeof(Institution) || t.ClrType == typeof(AppUser) || typeof(IInstitutionOwned).IsAssignableFrom(t.ClrType))
            .SelectMany(t => t.GetProperties().Select(p => p.Name)).Where(AuditTrail.IsRecorded).ToHashSet()));
        Assert.Empty(fields.Except(AuditTrail.Labels.Keys));
    }

    private static Task<List<AuditEntry>> EntriesAsync(TestApp app, string id) => app.WithDbAsync(db =>
        db.AuditEntries.IgnoreQueryFilters().Where(e => e.EntityId == id).OrderBy(e => e.Id).ToListAsync());
}
