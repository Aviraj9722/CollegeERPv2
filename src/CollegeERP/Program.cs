using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using CollegeERP;
using CollegeERP.Controllers;
using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("The setting ConnectionStrings:DefaultConnection is missing. See README.md, \"Run it on your computer\".");
    return 1;
}

var identityNumberKey = builder.Configuration[IdentityNumberProtector.Setting];
if (!IdentityNumberProtector.IsValidKey(identityNumberKey))
{
    Console.Error.WriteLine($"The setting {IdentityNumberProtector.Setting} is missing or not valid. See README.md, \"Run it on your computer\".");
    return 1;
}

var fileFolder = builder.Configuration[FileStorageFolder.Setting];
if (!FileStorageFolder.IsValid(fileFolder, Path.Combine(builder.Environment.ContentRootPath, "wwwroot")))
{
    Console.Error.WriteLine($"The setting {FileStorageFolder.Setting} is missing, not a full path, or inside the web folder. See README.md, \"Run it on your computer\".");
    return 1;
}

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllersWithViews()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => new OwnWordsLocalizer(factory.Create(typeof(SharedResource)), new HttpContextAccessor()));
builder.Services.AddSingleton<IConfigureOptions<MvcOptions>, LocalizedModelBindingMessages>();
// Class pages have one field for each student. The usual limit of about 1,000 is too low for a large college.
builder.Services.Configure<FormOptions>(options => options.ValueCountLimit = 10000);
builder.Services.Configure<MvcOptions>(options =>
{
    options.MaxModelBindingCollectionSize = 10000;
    options.Filters.Add<OwnWordsFilter>();
});
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(SupportedLanguages.FormattingCulture, SupportedLanguages.Default);
    options.SupportedCultures = [new CultureInfo(SupportedLanguages.FormattingCulture)];
    options.SupportedUICultures = SupportedLanguages.UiCultures();
    // Only the person's own choice counts, not the language of the browser.
    options.RequestCultureProviders = [new CookieRequestCultureProvider()];
});
// Write Marathi, Hindi and other scripts as they are. HTML-sensitive characters are still escaped.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

builder.Services
    .AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddSignInManager<AppSignInManager>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddPasswordValidator<NotLoginNameValidator>()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>();

// Check the user, the roles and the institution on every request, so removed access stops at once.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "CollegeERP";
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.AccessDeniedPath = "/access-denied";
    options.Events.OnRedirectToLogin = context =>
    {
        var request = context.Request;
        var query = QueryString.Empty;
        if (context.HttpContext.Items.ContainsKey(AppSignInManager.SuspendedItem))
        {
            query = query.Add("suspended", "true");
        }
        else if (HttpMethods.IsGet(request.Method))
        {
            query = query.Add("returnUrl", request.PathBase + request.Path + request.QueryString);
        }

        var page = request.Path.StartsWithSegments("/admin") ? "/admin/login" : "/login";
        context.Response.Redirect(request.PathBase + page + query);
        return Task.CompletedTask;
    };
});

// Lockout protects one account. This stops one address from trying a common password on many accounts.
// High enough for a school where everybody shares one address.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AccountController.SignInLimit, context => RateLimitPartition.GetSlidingWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 60 }));
});

// Every page needs a signed-in user unless it says [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddScoped<ICurrentInstitution, CurrentInstitution>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddSingleton(new FileStorageFolder(fileFolder!));
builder.Services.AddScoped<IFileStorage, FileStorage>();
builder.Services.AddScoped<IModuleService, ModuleService>();
builder.Services.AddScoped<IAcademicYearService, AcademicYearService>();
builder.Services.AddScoped<IStructureService, StructureService>();
builder.Services.AddScoped<IStartingSetupService, StartingSetupService>();
builder.Services.AddScoped<IInstitutionSettings, InstitutionSettings>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<INumberSeriesService, NumberSeriesService>();
builder.Services.AddScoped<ISubjectService, SubjectService>();
builder.Services.AddScoped<IEnrolmentService, EnrolmentService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IReportFiles, ReportFiles>();
builder.Services.AddScoped<IStudentReportService, StudentReportService>();
builder.Services.AddScoped<IStudentDocumentService, StudentDocumentService>();
builder.Services.AddScoped<IInstitutionService, InstitutionService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddSingleton<IIdentityNumberProtector>(new IdentityNumberProtector(identityNumberKey!));
builder.Services.AddScoped<SetupCommand>();

var app = builder.Build();

if (args.FirstOrDefault() == "setup")
{
    await using var scope = app.Services.CreateAsyncScope();
    return await scope.ServiceProvider.GetRequiredService<SetupCommand>().RunAsync();
}

app.UseRequestLocalization();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();

// A temporary password must be changed before anything else can be opened.
app.Use(async (context, next) =>
{
    if (context.User.HasClaim(AppClaims.MustChangePassword, "true") &&
        !context.Request.Path.StartsWithSegments("/account/change-password") &&
        !context.Request.Path.StartsWithSegments("/account/logout") &&
        !context.Request.Path.StartsWithSegments("/language"))
    {
        context.Response.Redirect(context.Request.PathBase + "/account/change-password");
        return;
    }

    await next();
});

app.UseAuthorization();
app.MapControllers();
app.Run();
return 0;

public partial class Program;
