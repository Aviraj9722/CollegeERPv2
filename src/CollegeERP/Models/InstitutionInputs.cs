using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public class InstitutionProfileInput
{
    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Address { get; set; }

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Url, StringLength(200)]
    public string? Website { get; set; }

    [StringLength(500), Display(Name = "Affiliation details")]
    public string? Affiliation { get; set; }
}

public class InstitutionEditInput : InstitutionProfileInput
{
    [EnumDataType(typeof(InstitutionType))]
    public InstitutionType Type { get; set; }
}

public sealed class InstitutionCreateInput : InstitutionEditInput
{
    [Required, RegularExpression("^[A-Za-z0-9-]{2,20}$", ErrorMessage = "Use 2 to 20 letters, digits or hyphens.")]
    [Display(Name = "Institution code")]
    public string Code { get; set; } = "";

    [Required, StringLength(150), Display(Name = "Administrator's full name")]
    public string AdminFullName { get; set; } = "";

    [Required, RegularExpression(UserEditInput.LoginNamePattern, ErrorMessage = UserEditInput.LoginNameHelp)]
    [Display(Name = "Administrator's login name")]
    public string AdminLoginName { get; set; } = "";
}

public sealed record InstitutionListItem(Guid Id, string Code, string Name, InstitutionType Type, bool IsActive, int UserCount);

public sealed record InstitutionEditPage(Institution Institution, InstitutionEditInput Input, IReadOnlyList<UserListItem> Administrators);
