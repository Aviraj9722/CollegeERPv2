using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CollegeERP.Models;

// Somebody who works here, with or without a login. Later modules choose teachers from these records, not from the users.
public sealed class StaffProfile : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }

    // The database cannot check the institution of a user, so StaffService does.
    [MaxLength(450)] public string? UserId { get; set; }
    [MaxLength(30)] public string? EmployeeNo { get; set; }
    [MaxLength(150)] public required string Name { get; set; }
    [MaxLength(100)] public string? Designation { get; set; }
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(256)] public string? Email { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
}

public enum StaffDocumentType
{
    [Display(Name = "Resume")] Resume,
    [Display(Name = "Identity document")] IdentityDocument,
    [Display(Name = "Certificate")] Certificate,
    [Display(Name = "Other")] Other
}

public sealed class StaffDocument : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StaffProfileId { get; init; }
    public StaffDocumentType Type { get; set; }
    public Guid FileId { get; init; }
    public StoredFile? File { get; init; }
}

public sealed class StaffInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(150, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = "";

    [StringLength(30, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Employee number")]
    public string? EmployeeNo { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Designation")]
    public string? Designation { get; set; }

    [Phone(ErrorMessage = ValidationMessages.Phone), StringLength(30, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact number")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = ValidationMessages.Email), StringLength(256, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Contact email")]
    public string? Email { get; set; }

    [StringLength(500, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Address")]
    public string? Address { get; set; }

    [Display(Name = "Login of this person")]
    public string? UserId { get; set; }

    // Users of the institution who are not linked to somebody else. Set by the controller, never by the browser.
    [BindNever] public IReadOnlyList<UserChoice> AvailableUsers { get; set; } = [];
}

public sealed record UserChoice(string Id, string FullName, string LoginName);

public sealed record StaffListItem(Guid Id, string? EmployeeNo, string Name, string? Designation, string? Phone, string? LoginName);

public sealed record StaffDocumentItem(StaffDocument Document, string? UploadedBy);

public sealed record StaffPage(StaffProfile Staff, string? LoginName, IReadOnlyList<StaffDocumentItem> Documents);
