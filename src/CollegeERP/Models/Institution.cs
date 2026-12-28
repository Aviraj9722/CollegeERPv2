using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// A label only. No feature may behave differently because of the type.
public enum InstitutionType
{
    [Display(Name = "School")] School,
    [Display(Name = "Junior college")] JuniorCollege,
    [Display(Name = "College")] College,
    [Display(Name = "Institute")] Institute,
    [Display(Name = "Other")] Other
}

public sealed class Institution
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Upper case. Users type it to sign in, so it does not change after creation.
    [MaxLength(20)] public required string Code { get; set; }
    [MaxLength(200)] public required string Name { get; set; }
    public InstitutionType Type { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(256)] public string? Email { get; set; }
    [MaxLength(200)] public string? Website { get; set; }
    [MaxLength(500)] public string? Affiliation { get; set; }

    // Pictures for printed documents.
    public Guid? LogoFileId { get; set; }
    public Guid? StampFileId { get; set; }
    public Guid? SignatureFileId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
