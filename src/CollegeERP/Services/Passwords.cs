using System.Security.Cryptography;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public static class Passwords
{
    // Leaves out characters that look alike, because people copy these by hand.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    public static string CreateTemporary() => RandomNumberGenerator.GetString(Alphabet, 12);

    // Replaces the password, ends open sessions, clears any lockout and forces a change at next sign-in.
    public static async Task<string> IssueTemporaryPasswordAsync(this UserManager<AppUser> userManager, AppUser user)
    {
        var password = CreateTemporary();
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        user.MustChangePassword = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        (await userManager.ResetPasswordAsync(user, token, password)).ThrowIfFailed();
        return password;
    }

    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Code)));
        }
    }
}

public sealed class NotLoginNameValidator(IStringLocalizer<SharedResource> localizer) : IPasswordValidator<AppUser>
{
    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
    {
        var loginName = user.LoginName ?? user.UserName;
        return Task.FromResult(string.Equals(password, loginName, StringComparison.OrdinalIgnoreCase)
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordIsLoginName",
                Description = localizer["The password cannot be the same as the login name."]
            })
            : IdentityResult.Success);
    }
}
