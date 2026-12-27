using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// The words an institution may replace with its own.
public enum Word
{
    [Display(Name = "Programme")] Programme,
    [Display(Name = "Level")] Level,
    [Display(Name = "Section")] Section,
    [Display(Name = "Term")] Term,
    [Display(Name = "Enrolment number")] EnrolmentNumber,
    [Display(Name = "Roll number")] RollNumber,
    [Display(Name = "Guardian")] Guardian
}

public sealed class InstitutionLabel : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Word Word { get; init; }
    [MaxLength(50)] public required string Text { get; set; }
}

public enum LookupList
{
    [Display(Name = "Category")] Category,
    [Display(Name = "Religion")] Religion,
    [Display(Name = "Caste")] Caste,
    [Display(Name = "Blood group")] BloodGroup,
    [Display(Name = "Social reservation")] SocialReservation,
    [Display(Name = "Relation")] Relation,
    [Display(Name = "Document type")] DocumentType,
    [Display(Name = "Payment mode")] PaymentMode
}

public sealed class LookupValue : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public LookupList List { get; init; }
    [MaxLength(100)] public required string Value { get; init; }
    public int Order { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum CustomFieldKind
{
    [Display(Name = "Text")] Text,
    [Display(Name = "Number")] Number,
    [Display(Name = "Date")] Date,
    [Display(Name = "Yes or no")] YesNo,
    [Display(Name = "List")] List
}

// An extra field on the admission form.
public sealed class CustomField : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(100)] public required string Label { get; init; }
    public CustomFieldKind Kind { get; init; }
    public bool IsRequired { get; set; }

    // One choice per line, only for a list.
    [MaxLength(2000)] public string? Options { get; set; }
    public int Order { get; set; }
    public bool IsActive { get; set; } = true;

    public IReadOnlyList<string> Choices => Options?.Split('\n') ?? [];
}

// The built-in parts of the admission form that an institution may hide or require.
public enum AdmissionField
{
    [Display(Name = "Middle name")] MiddleName,
    [Display(Name = "Last name")] LastName,
    [Display(Name = "Name in regional language")] RegionalName,
    [Display(Name = "Husband's name")] HusbandName,
    [Display(Name = "Mobile number")] Mobile,
    [Display(Name = "Blood group")] BloodGroup,
    [Display(Name = "Identity number")] IdentityNumber,
    [Display(Name = "Category")] Category,
    [Display(Name = "Religion")] Religion,
    [Display(Name = "Caste")] Caste,
    [Display(Name = "Permanent address")] PermanentAddress,
    [Display(Name = "Current address")] CurrentAddress,
    [Display(Name = "Social reservation")] SocialReservation,
    [Display(Name = "Guardian")] Guardians,
    [Display(Name = "Past education")] PastEducation,
    [Display(Name = "Photo")] Photo,
    [Display(Name = "Signature")] Signature
}

public enum FieldRule
{
    [Display(Name = "Optional")] Optional,
    [Display(Name = "Required")] Required,
    [Display(Name = "Hidden")] Hidden
}

public sealed class AdmissionFieldSetting : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public AdmissionField Field { get; init; }
    public FieldRule Rule { get; set; }
}

// A document that students must hand in. An empty programme or category means every one.
public sealed class RequiredDocument : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(100)] public required string DocumentType { get; init; }
    public Guid? ProgrammeId { get; init; }
    public Programme? Programme { get; init; }
    [MaxLength(100)] public string? Category { get; init; }
}
