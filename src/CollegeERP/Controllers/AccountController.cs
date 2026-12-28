using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Controllers;

public sealed class AccountController(
    AppDbContext db, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    // Shared by both sign-in pages. See Program.cs.
    public const string SignInLimit = "sign-in";

    [HttpGet("/login"), AllowAnonymous]
    public IActionResult Login(string? returnUrl, bool suspended = false)
    {
        if (suspended)
        {
            ModelState.AddModelError("", localizer["Your institution is suspended. Contact the platform administrator."]);
        }

        return View(new LoginInput { ReturnUrl = returnUrl });
    }

    [HttpPost("/login"), AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting(SignInLimit)]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var code = input.InstitutionCode.Trim().ToUpperInvariant();
        var loginName = AppUser.NormalizeLoginName(input.LoginName);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Institution!.Code == code && u.LoginName == loginName);
        return await SignInAsync(user, input.Password) ? RedirectAfterSignIn(input.ReturnUrl) : Failed(input);
    }

    [HttpGet("/admin/login"), AllowAnonymous]
    public IActionResult AdminLogin(string? returnUrl) => View(new AdminLoginInput { ReturnUrl = returnUrl });

    [HttpPost("/admin/login"), AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting(SignInLimit)]
    public async Task<IActionResult> AdminLogin(AdminLoginInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var user = await userManager.FindByNameAsync(input.Email.Trim());
        if (user is not null && !await userManager.IsInRoleAsync(user, RoleNames.PlatformAdmin))
        {
            user = null;
        }

        return await SignInAsync(user, input.Password) ? RedirectAfterSignIn(input.ReturnUrl) : Failed(input);
    }

    [HttpPost("/account/logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var page = User.IsInRole(RoleNames.PlatformAdmin) ? "/admin/login" : "/login";
        await signInManager.SignOutAsync();
        return LocalRedirect(page);
    }

    [HttpGet("/account/change-password")]
    public IActionResult ChangePassword() => View(new ChangePasswordInput());

    [HttpPost("/account/change-password"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
    {
        if (ModelState.IsValid && input.NewPassword == input.CurrentPassword)
        {
            ModelState.AddModelError(nameof(input.NewPassword), localizer["Choose a password that differs from the current one."]);
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var user = await CurrentUserAsync();
        user.MustChangePassword = false; // Saved together with the new password, or not at all.
        var result = await userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(input);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Status"] = localizer["Your password was changed."].Value;
        return LocalRedirect("/");
    }

    [HttpGet("/account/profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await CurrentUserAsync();
        return View(new OwnProfileInput { FullName = user.FullName, Email = user.Email, PhoneNumber = user.PhoneNumber });
    }

    [HttpPost("/account/profile"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(OwnProfileInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var user = await CurrentUserAsync();
        user.FullName = input.FullName.Trim();
        user.Email = input.Email?.Trim();
        user.PhoneNumber = input.PhoneNumber?.Trim();
        (await userManager.UpdateAsync(user)).ThrowIfFailed();
        TempData["Status"] = localizer["Your profile was saved."].Value;
        return RedirectToAction(nameof(Profile));
    }

    private async Task<AppUser> CurrentUserAsync() =>
        await userManager.GetUserAsync(User) ?? throw new InvalidOperationException("The signed-in user no longer exists.");

    private async Task<bool> SignInAsync(AppUser? user, string password)
    {
        if (user is null)
        {
            // Takes about as long as a real check, so response time does not reveal which accounts exist.
            userManager.PasswordHasher.HashPassword(new AppUser { FullName = "" }, password);
            return false;
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await signInManager.SignInAsync(user, isPersistent: false);
        }

        return result.Succeeded;
    }

    private IActionResult RedirectAfterSignIn(string? returnUrl) =>
        LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");

    private IActionResult Failed(object input)
    {
        // One message for every failure, so nobody can find out which value was wrong.
        ModelState.AddModelError("", localizer["Sign-in failed. Check your details and try again."]);
        return View(input);
    }
}
