using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CollegeERP.Models;

public sealed class AppUser : IdentityUser
{
    // Null only for platform admins.
    public Guid? InstitutionId { get; set; }
    public Institution? Institution { get; set; }

    // What the person types. Unique within one institution, always lower case.
    [MaxLength(50)] public string? LoginName { get; set; }
    [MaxLength(150)] public required string FullName { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // Identity needs a user name that is unique across the whole platform, so it combines both parts.
    public static string UserNameFor(Guid institutionId, string loginName) =>
        $"{institutionId:N}.{NormalizeLoginName(loginName)}";

    public static string NormalizeLoginName(string loginName) => loginName.Trim().ToLowerInvariant();
}
