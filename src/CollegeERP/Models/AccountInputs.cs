using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public sealed class LoginInput
{
    [Required, StringLength(20), Display(Name = "Institution code")]
    public string InstitutionCode { get; set; } = "";

    [Required, StringLength(50), Display(Name = "Login name")]
    public string LoginName { get; set; } = "";

    [Required, StringLength(128), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class AdminLoginInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(128), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordInput
{
    [Required, StringLength(128), DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(128, MinimumLength = 8, ErrorMessage = "The new password must have at least 8 characters.")]
    [DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Repeat new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The two new passwords are different.")]
    public string ConfirmPassword { get; set; } = "";
}

// Has no role field on purpose: people cannot change their own access here.
public sealed class OwnProfileInput
{
    [Required, StringLength(150), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [EmailAddress, StringLength(256), Display(Name = "Contact email")]
    public string? Email { get; set; }

    [Phone, StringLength(30), Display(Name = "Contact number")]
    public string? PhoneNumber { get; set; }
}
