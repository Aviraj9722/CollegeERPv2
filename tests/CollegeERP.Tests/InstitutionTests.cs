using System.Net;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using UglyToad.PdfPig;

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
    public async Task Failure_part_way_leaves_neither_institution_nor_user()
    {
        using var app = await TestApp.StartAsync();
        var owner = await app.PlatformAdminAsync();
        // Giving the role is the last step, after the institution and the user were saved.
        await app.WithDbAsync(db => db.Roles.Where(r => r.Name == RoleNames.Administrator).ExecuteDeleteAsync());
        var response = await owner.PostAsync("/admin/institutions/create", "/admin/institutions/create",
            ("Code", "AAA"), ("Name", "First"), ("Type", "School"), ("AdminFullName", "Asha"), ("AdminLoginName", "office"));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(0, await app.WithDbAsync(db => db.Institutions.CountAsync()));
        Assert.Equal(TestApp.AdminEmail, await app.WithDbAsync(db => db.Users.Select(u => u.UserName).SingleAsync()));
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

    [Fact]
    public async Task Profile_pictures_are_saved_and_wrong_files_are_refused()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        var stranger = await app.InstitutionAdminAsync("BBB");
        const string page = "/institution/profile";
        var png = Picture(1200, 300);
        (await admin.UploadAsync(page, page, [("Name", "AAA School")], ("Logo", "logo.png", png), ("Stamp", "stamp.png", png), ("Signature", "sign.png", png)))
            .ShouldRedirectTo(page);
        foreach (var image in new[] { "Logo", "Stamp", "Signature" })
        {
            Assert.Contains($"{page}/images/{image}", await admin.ReadAsync(page));
            using var picture = SKBitmap.Decode(await (await admin.GetAsync($"{page}/images/{image}")).Content.ReadAsByteArrayAsync());
            Assert.Equal((600, 150), (picture.Width, picture.Height));
            Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{page}/images/{image}")).StatusCode);
        }

        var before = await SavedAsync();
        Assert.Equal(3, new[] { before.LogoFileId, before.StampFileId, before.SignatureFileId }.Distinct().Count());
        var tooLarge = png.Concat(new byte[5 * 1024 * 1024]).ToArray();
        foreach (var (content, message) in new[]
        {
            ("GIF89a"u8.ToArray(), "Choose a JPG or PNG picture."), ("%PDF-1.7"u8.ToArray(), "Choose a JPG or PNG picture."),
            ("<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray(), "Choose a JPG or PNG picture."), (tooLarge, "The file must not be larger than 5 MB.")
        })
        {
            // The good logo next to the bad stamp is not saved either.
            var refused = await admin.UploadAsync(page, page, [("Name", "Changed")], ("Logo", "logo.png", png), ("Stamp", "stamp.png", content));
            await refused.ShouldShowAsync(message);
        }

        var after = await SavedAsync();
        Assert.Equal(("AAA School", before.LogoFileId, before.StampFileId), (after.Name, after.LogoFileId, after.StampFileId));

        // An empty box keeps the picture.
        await admin.PostAsync(page, page, ("Name", "New name"));
        Assert.Equal(("New name", before.LogoFileId), ((await SavedAsync()).Name, (await SavedAsync()).LogoFileId));
        var history = await admin.ReadAsync(page + "/history");
        Assert.Contains("Logo: Uploaded", history);
        Assert.Contains("Stamp: Uploaded", history);

        Task<Institution> SavedAsync() => app.WithDbAsync(db => db.Institutions.AsNoTracking().SingleAsync(i => i.Code == "AAA"));
    }

    [Fact]
    public async Task New_logo_is_on_reports_printed_after_that()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        Assert.Empty(await LogosAsync());
        await admin.UploadAsync("/institution/profile", "/institution/profile", [("Name", "AAA School")], ("Logo", "logo.png", Picture(400, 100)));
        Assert.Equal((400, 100), Assert.Single(await LogosAsync()));
        await admin.UploadAsync("/institution/profile", "/institution/profile", [("Name", "AAA School")], ("Logo", "logo.png", Picture(200, 100)));
        Assert.Equal((200, 100), Assert.Single(await LogosAsync()));

        async Task<List<(int, int)>> LogosAsync()
        {
            var file = await admin.PostAsync("/students/reports/Gender", "/students/reports/Gender/export", ("format", "Pdf"));
            using var pdf = PdfDocument.Open(await file.Content.ReadAsByteArrayAsync());
            return pdf.GetPages().SelectMany(p => p.GetImages()).Select(i => (i.WidthInSamples, i.HeightInSamples)).ToList();
        }
    }

    private static byte[] Picture(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Blue);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }
}
