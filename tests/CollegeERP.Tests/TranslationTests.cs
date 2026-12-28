using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Tests;

public sealed class TranslationTests
{
    [Fact]
    public async Task Service_message_is_translated_and_keeps_its_value()
    {
        using var app = await TestApp.StartAsync();
        await app.CreateInstitutionAsync("AAA");
        var owner = await app.PlatformAdminAsync();
        await owner.ChooseAsync("hi");
        var response = await owner.PostAsync("/admin/institutions/create", "/admin/institutions/create",
            ("Code", "aaa"), ("Name", "Second"), ("Type", "School"), ("AdminFullName", "A"), ("AdminLoginName", "office"));
        await response.ShouldShowAsync("कोड AAA पहले से उपयोग में है।");
    }

    [Fact]
    public async Task Status_and_error_messages_are_translated()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.AddUserAsync("clerk", "Staff");
        await admin.ChooseAsync("mr");
        var clerk = await app.UserIdAsync("AAA", "clerk");
        await admin.PostAsync("/institution/users", $"/institution/users/{clerk}/status", ("active", "false"));
        Assert.Contains("User clerk यांना निष्क्रिय केले आहे.", await admin.ReadAsync("/institution/users"));

        var self = await app.UserIdAsync("AAA", "office");
        await admin.PostAsync("/institution/users", $"/institution/users/{self}/status", ("active", "false"));
        Assert.Contains("हा एकमेव सक्रिय प्रशासक आहे.", await admin.ReadAsync("/institution/users"));
    }

    [Fact]
    public async Task Missing_translation_shows_the_English_text()
    {
        using var app = await TestApp.StartAsync();
        CultureInfo.CurrentUICulture = new CultureInfo("hi");
        var localizer = app.Services.GetRequiredService<IStringLocalizer<SharedResource>>();
        Assert.Equal("सहेजें", localizer["Save"]);
        Assert.Equal("Not translated: 5", localizer["Not translated: {0}", 5]);
    }

    [Fact]
    public async Task Not_found_page_is_translated()
    {
        using var app = await TestApp.StartAsync();
        var owner = await app.PlatformAdminAsync();
        await owner.ChooseAsync("hi");
        var response = await owner.GetAsync("/no-such-page");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("यह पेज या रिकॉर्ड नहीं मिला।", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Validation_messages_name_the_field_in_the_same_language()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.ChooseAsync("mr");
        var response = await admin.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "clerk"), ("FullName", ""), ("Email", "wrong"));
        await response.ShouldShowAsync("पूर्ण नाव भरणे आवश्यक आहे.");
        await response.ShouldShowAsync("संपर्क ईमेल मध्ये योग्य ईमेल पत्ता लिहा.");

        // Role rules run only once the fields themselves are valid.
        response = await admin.PostAsync("/institution/users/create", "/institution/users/create",
            ("LoginName", "clerk"), ("FullName", "Clerk"));
        await response.ShouldShowAsync("किमान एक भूमिका निवडा.");
    }

    [Fact]
    public async Task Unreadable_value_gives_a_translated_message()
    {
        using var app = await TestApp.StartAsync();
        var owner = await app.PlatformAdminAsync();
        await owner.ChooseAsync("mr");
        var response = await owner.PostAsync("/admin/institutions/create", "/admin/institutions/create", ("Type", "Nonsense"));
        await response.ShouldShowAsync("प्रकार साठी 'Nonsense' हे मूल्य योग्य नाही.");
    }

    [Theory]
    [InlineData("wrong password", "another password", "पासवर्ड गलत है।")]
    [InlineData(TestApp.Password, "administrator", "पासवर्ड और लॉगिन नाम एक जैसे नहीं हो सकते।")]
    public async Task Password_rules_are_translated(string current, string next, string expected)
    {
        using var app = await TestApp.StartAsync();
        var temporary = await app.CreateInstitutionAsync("AAA", "administrator");
        var admin = await app.FirstSignInAsync("AAA", "administrator", temporary);
        await admin.ChooseAsync("hi");
        var response = await admin.PostAsync("/account/change-password", "/account/change-password",
            ("CurrentPassword", current), ("NewPassword", next), ("ConfirmPassword", next));
        await response.ShouldShowAsync(expected);
    }

    [Fact]
    public async Task Pages_show_translated_headings_and_unchanged_data()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.SchoolAsync("AAA");
        await admin.AddUserAsync("clerk", "Accountant");
        var owner = await app.PlatformAdminAsync();
        var clerk = await app.UserIdAsync("AAA", "clerk");
        var institution = await app.WithDbAsync(db => db.Institutions.Select(i => i.Id).SingleAsync());
        var student = await app.AdmitAsync(admin, "AAA", "Asha");
        var (year, level) = await app.InInstitutionAsync("AAA", async db => (await db.AcademicYears.Select(y => y.Id).SingleAsync(), await db.Levels.Select(l => l.Id).SingleAsync()));
        await admin.PostAsync("/institution/staff/create", "/institution/staff/create", ("Name", "Usha"));
        var person = await app.InInstitutionAsync("AAA", db => db.StaffProfiles.Select(s => s.Id).SingleAsync());
        (Browser Browser, string Page, string Hindi, string Marathi)[] pages =
        [
            (app.NewBrowser(), "/login", "साइन इन करें", "साइन इन करा"),
            (app.NewBrowser(), "/admin/login", "प्लेटफ़ॉर्म एडमिन साइन इन", "प्लॅटफॉर्म ॲडमिन साइन इन"),
            (admin, "/", "स्वागत है, AAA Admin।", "स्वागत आहे, AAA Admin."),
            (admin, "/account/profile", "मेरी जानकारी", "माझी माहिती"),
            (admin, "/account/change-password", "पासवर्ड बदलें", "पासवर्ड बदला"),
            (admin, "/institution/profile", "संस्था की जानकारी", "संस्थेची माहिती"),
            (admin, "/institution/profile", "मुहर", "शिक्का"),
            (admin, "/institution/users", "उपयोगकर्ता जोड़ें", "वापरकर्ता जोडा"),
            (admin, "/institution/users/create", "लेखापाल", "लेखापाल"),
            (admin, $"/institution/users/{clerk}", "लॉगिन नाम: clerk", "लॉगिन नाव: clerk"),
            (admin, $"/institution/users/{clerk}/history", "User clerk का इतिहास", "User clerk: इतिहास"),
            (admin, "/institution/staff", "कर्मचारी जोड़ें", "कर्मचारी जोडा"),
            (admin, "/institution/staff/create", "इस व्यक्ति का लॉगिन", "या व्यक्तीचे लॉगिन"),
            (admin, $"/institution/staff/{person}", "ये दस्तावेज़ केवल प्रशासक खोल सकते हैं।", "ही कागदपत्रे फक्त प्रशासक उघडू शकतात."),
            (admin, $"/institution/staff/{person}/edit", "कर्मचारी की जानकारी संपादित करें", "कर्मचाऱ्याची माहिती संपादित करा"),
            (admin, "/setup", "शैक्षणिक संरचना", "शैक्षणिक रचना"),
            (admin, "/setup/years", "शैक्षणिक वर्ष जोड़ें", "शैक्षणिक वर्ष जोडा"),
            (admin, "/setup", "विद्यार्थियों को प्रवेश देने से पहले", "विद्यार्थ्यांना प्रवेश देण्यापूर्वी"),
            (admin, $"/setup/years/{year}/calendar", "सोमवार", "कामाचे दिवस आणि सुट्ट्या"),
            (admin, "/setup/programmes", "सत्र पद्धतियाँ", "सत्र पद्धती"),
            (admin, "/setup/words", "अपने शब्द", "आपले शब्द"),
            (admin, "/setup/lists/Category", "नए मान, हर पंक्ति में एक", "नवीन मूल्ये, प्रत्येक ओळीत एक"),
            (admin, "/setup/admission-form", "अतिरिक्त जानकारियाँ", "अतिरिक्त माहितीचे रकाने"),
            (admin, "/setup/required-documents", "आवश्यक दस्तावेज़", "आवश्यक कागदपत्रे"),
            (admin, "/setup/number-formats", "संख्या के प्रारूप", "क्रमांकांचे नमुने"),
            (admin, "/setup/subjects", "विषय", "विषय"),
            (admin, "/setup/subject-groups", "विषय समूह", "विषय गट"),
            (admin, $"/setup/years/{year}/subject-groups/create", "विषय समूह जोड़ें", "विषय गट जोडा"),
            (admin, "/students/classes", "कक्षाएँ", "वर्ग"),
            (admin, $"/students/classes/{year}/{level}", "इस कक्षा में अभी किसी का नामांकन नहीं है।", "या वर्गात अजून कोणाचीही नोंदणी नाही."),
            (admin, $"/students/{student}/enrol", "Asha का नामांकन करें", "Asha यांची नोंदणी करा"),
            (admin, "/students/promotions", "अगले वर्ष में ले जाना", "पुढील वर्षात नेणे"),
            (admin, $"/students/promotions/create?from={year}&level={level}", "Primary – Class 1 को अगले वर्ष में ले जाएँ", "Primary – Class 1 पुढील वर्षात न्या"),
            (admin, "/students", "नया प्रवेश", "नवीन प्रवेश"),
            (admin, "/students/reports", "रिपोर्ट", "अहवाल"),
            (admin, "/students/reports/Category", "समूह का आधार", "गटाचा आधार"),
            (admin, "/students/create", "व्यक्तिगत जानकारी", "वैयक्तिक माहिती"),
            (owner, "/admin/institutions", "संस्था जोड़ें", "संस्था जोडा"),
            (owner, "/admin/institutions/create", "जूनियर कॉलेज", "कनिष्ठ महाविद्यालय"),
            (owner, $"/admin/institutions/{institution}", "AAA Admin का पासवर्ड रीसेट करें", "AAA Admin यांचा पासवर्ड रीसेट करा")
        ];
        foreach (var (browser, page, hindi, marathi) in pages)
        {
            await browser.ChooseAsync("hi");
            Assert.Contains(hindi, await browser.ReadAsync(page));
            await browser.ChooseAsync("mr");
            Assert.Contains(marathi, await browser.ReadAsync(page));
        }

        var list = await admin.ReadAsync("/institution/users");
        Assert.Contains("<td>User clerk</td>", list);
        Assert.Contains("<td>clerk</td>", list);
        Assert.Contains("<td>लेखापाल</td>", list);
        Assert.Contains("value=\"Accountant\"", await admin.ReadAsync("/institution/users/create"));
        Assert.Contains("<td>शाळा</td>", await owner.ReadAsync("/admin/institutions"));
    }

    [Fact]
    public async Task Role_given_in_Marathi_is_stored_as_usual()
    {
        using var app = await TestApp.StartAsync();
        var admin = await app.InstitutionAdminAsync("AAA");
        await admin.ChooseAsync("mr");
        await admin.AddUserAsync("clerk", "Accountant");
        var id = await app.UserIdAsync("AAA", "clerk");
        Assert.Equal("Accountant", await app.WithDbAsync(db =>
            (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == id select r.Name).SingleAsync()));
    }
}
