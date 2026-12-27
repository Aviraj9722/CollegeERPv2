using System.Security.Claims;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CollegeERP.Services;

public static class AppClaims
{
    public const string InstitutionId = "institution_id";
    public const string FullName = "full_name";
    public const string MustChangePassword = "must_change_password";
}

public sealed class AppClaimsPrincipalFactory(
    UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser, IdentityRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaims.FullName, user.FullName));
        if (user.InstitutionId is { } institutionId)
        {
            identity.AddClaim(new Claim(AppClaims.InstitutionId, institutionId.ToString()));
        }

        if (user.MustChangePassword)
        {
            identity.AddClaim(new Claim(AppClaims.MustChangePassword, "true"));
        }

        return identity;
    }
}
