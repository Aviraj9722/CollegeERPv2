using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public sealed class LoginInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(20, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Institution code")]
    public string InstitutionCode { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(50, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Login name")]
    public string LoginName { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(128, ErrorMessage = ValidationMessages.MaxLength)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class AdminLoginInput
{
    [Required(ErrorMessage = ValidationMessages.Required), EmailAddress(ErrorMessage = ValidationMessages.Email)]
    [StringLength(256, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(128, ErrorMessage = ValidationMessages.MaxLength)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(128, ErrorMessage = ValidationMessages.MaxLength), DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "The new password must have at least 8 characters.")]
    [DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), DataType(DataType.Password)]
    [Display(Name = "Repeat new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The two new passwords are different.")]
    public string ConfirmPassword { get; set; } = "";
}

// Has no role field on purpose: people cannot change their own access here.
public sealed class OwnProfileInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(150, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [EmailAddress(ErrorMessage = ValidationMessages.Email), StringLength(256, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact email")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = ValidationMessages.Phone), StringLength(30, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact number")]
    public string? PhoneNumber { get; set; }
}
