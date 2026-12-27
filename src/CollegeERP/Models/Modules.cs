using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public enum Module
{
    [Display(Name = "Students")] Students,
    [Display(Name = "Attendance")] Attendance,
    [Display(Name = "Results")] Results,
    [Display(Name = "Certificates")] Certificates,
    [Display(Name = "Library")] Library,
    [Display(Name = "Labs")] Labs,
    [Display(Name = "Alumni")] Alumni
}

public static class Modules
{
    // Only these can be switched on. The change that builds a module adds it here.
    public static readonly IReadOnlyList<Module> Built = [Module.Students];
}

// Which modules an institution has. Not IInstitutionOwned, because the platform admin sets it for other institutions.
// Every query must therefore name the institution itself.
public sealed class InstitutionModule
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; init; }
    public Module Module { get; init; }
    public bool IsEnabled { get; set; }
}

// Which modules a staff user may open. Kept while the module is off for the institution.
public sealed class UserModule : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(450)] public required string UserId { get; init; }
    public Module Module { get; set; }
}
