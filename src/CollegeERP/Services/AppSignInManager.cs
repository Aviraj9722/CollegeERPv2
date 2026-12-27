using System.Security.Claims;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Services;

// Refuses deactivated users and users of a suspended institution, both at sign-in and on every later request.
public sealed class AppSignInManager(
    UserManager<AppUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<AppUser> claimsFactory,
    IOptions<IdentityOptions> options,
    ILogger<SignInManager<AppUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<AppUser> confirmation,
    AppDbContext db)
    : SignInManager<AppUser>(userManager, contextAccessor, claimsFactory, options, logger, schemes, confirmation)
{
    public const string SuspendedItem = "institution-suspended";

    public override async Task<bool> CanSignInAsync(AppUser user)
    {
        if (!user.IsActive || !await base.CanSignInAsync(user))
        {
            return false;
        }

        if (user.InstitutionId is null || await db.Institutions.AnyAsync(i => i.Id == user.InstitutionId && i.IsActive))
        {
            return true;
        }

        Context.Items[SuspendedItem] = true;
        return false;
    }

    // Program.cs makes this run on every request.
    public override async Task<AppUser?> ValidateSecurityStampAsync(ClaimsPrincipal? principal)
    {
        var user = await base.ValidateSecurityStampAsync(principal);
        return user is not null && await CanSignInAsync(user) ? user : null;
    }
}
