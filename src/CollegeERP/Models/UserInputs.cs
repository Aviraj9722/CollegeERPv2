using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Models;

public class UserEditInput : IValidatableObject
{
    public const string LoginNamePattern = "^[A-Za-z0-9._-]{3,50}$";
    public const string LoginNameHelp = "Use 3 to 50 letters, digits, dots, hyphens or underscores.";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(150, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [EmailAddress(ErrorMessage = ValidationMessages.Email), StringLength(256, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact email")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = ValidationMessages.Phone), StringLength(30, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact number")]
    public string? PhoneNumber { get; set; }

    public List<string> Roles { get; set; } = [];

    // What a staff user may open. Administrators open everything the institution has.
    public List<Module> Modules { get; set; } = [];

    // The modules that can be ticked. Set by the controller, never by the browser.
    [BindNever] public IReadOnlyList<Module> AvailableModules { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();
        if (Roles.Count == 0)
        {
            yield return new ValidationResult(localizer["Choose at least one role."], [nameof(Roles)]);
        }
        else if (Roles.Except(RoleNames.Institution).Any())
        {
            yield return new ValidationResult(localizer["Choose roles from the list."], [nameof(Roles)]);
        }
    }
}

public sealed class UserCreateInput : UserEditInput
{
    [Required(ErrorMessage = ValidationMessages.Required), RegularExpression(LoginNamePattern, ErrorMessage = LoginNameHelp)]
    [Display(Name = "Login name")]
    public string LoginName { get; set; } = "";
}

public sealed record UserListItem(
    string Id, string LoginName, string FullName, IReadOnlyList<string> Roles, bool IsActive, bool MustChangePassword);

public sealed record UserEditPage(UserListItem User, UserEditInput Input);

// Shown once, straight after a login is created or its password is reset.
public sealed record IssuedCredentials(
    string FullName, string InstitutionCode, string LoginName, string TemporaryPassword, string BackUrl);
