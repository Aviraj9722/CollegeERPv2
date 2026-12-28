using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CollegeERP.Models;

public class InstitutionProfileInput
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(200, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Name")]
    public string Name { get; set; } = "";

    [StringLength(500, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Phone(ErrorMessage = ValidationMessages.Phone), StringLength(30, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = ValidationMessages.Email)]
    [StringLength(256, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Url(ErrorMessage = ValidationMessages.Url), StringLength(200, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Website")]
    public string? Website { get; set; }

    [StringLength(500, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Affiliation details")]
    public string? Affiliation { get; set; }
}

// What an administrator edits. The files belong to the institution, so the platform admin cannot add them.
public sealed class OwnInstitutionInput : InstitutionProfileInput
{
    [Display(Name = "Logo")]
    public IFormFile? Logo { get; set; }

    [Display(Name = "Stamp")]
    public IFormFile? Stamp { get; set; }

    [Display(Name = "Signature")]
    public IFormFile? Signature { get; set; }

    // Tells the page which pictures there are. Set by the controller, never by the browser.
    [BindNever] public Institution? Saved { get; set; }
}

public class InstitutionEditInput : InstitutionProfileInput
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [EnumDataType(typeof(InstitutionType), ErrorMessage = "Choose a type from the list.")]
    [Display(Name = "Type")]
    public InstitutionType Type { get; set; }
}

public sealed class InstitutionCreateInput : InstitutionEditInput
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [RegularExpression("^[A-Za-z0-9-]{2,20}$", ErrorMessage = "Use 2 to 20 letters, digits or hyphens.")]
    [Display(Name = "Institution code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(150, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Administrator's full name")]
    public string AdminFullName { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required)]
    [RegularExpression(UserEditInput.LoginNamePattern, ErrorMessage = UserEditInput.LoginNameHelp)]
    [Display(Name = "Administrator's login name")]
    public string AdminLoginName { get; set; } = "";
}

public sealed record InstitutionListItem(Guid Id, string Code, string Name, InstitutionType Type, bool IsActive, int UserCount);

public sealed record InstitutionEditPage(Institution Institution, InstitutionEditInput Input, IReadOnlyList<UserListItem> Administrators, IReadOnlyList<Module> Modules);
