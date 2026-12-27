namespace CollegeERP.Models;

public static class RoleNames
{
    public const string PlatformAdmin = "PlatformAdmin";
    public const string Administrator = "Administrator";
    public const string Accountant = "Accountant";
    public const string Staff = "Staff";

    // For [Authorize]: everyone who works in an institution.
    public const string AnyInstitutionRole = $"{Administrator},{Accountant},{Staff}";

    // The roles an institution administrator may give. PlatformAdmin is never in this list.
    public static readonly IReadOnlyList<string> Institution = [Administrator, Accountant, Staff];
}
