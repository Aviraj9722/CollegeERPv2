using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// Attributes here only check what a draft must obey too. StudentService checks the required fields on submission.
public sealed class StudentInput
{
    [Display(Name = "Academic year")]
    public Guid? AdmissionYearId { get; set; }

    [Display(Name = "Level")]
    public Guid? LevelId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Middle name")]
    public string? MiddleName { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Last name")]
    public string? LastName { get; set; }

    [StringLength(300, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name in regional language")]
    public string? RegionalName { get; set; }

    [StringLength(300, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Husband's name")]
    public string? HusbandName { get; set; }

    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Gender")]
    public Gender? Gender { get; set; }

    [RegularExpression(MobilePattern, ErrorMessage = ValidationMessages.Phone), Display(Name = "Mobile number")]
    public string? Mobile { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Blood group")]
    public string? BloodGroup { get; set; }

    // Never filled in from the saved number. Empty keeps what is saved.
    [StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Identity number")]
    public string? IdentityNumber { get; set; }

    public bool RemoveIdentityNumber { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Category")]
    public string? Category { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Religion")]
    public string? Religion { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Caste")]
    public string? Caste { get; set; }

    public AddressInput PermanentAddress { get; set; } = new();
    public AddressInput CurrentAddress { get; set; } = new();
    public List<string> Reservations { get; set; } = [];
    public List<GuardianInput> Guardians { get; set; } = [];

    // The position of the main contact in Guardians.
    public int MainContact { get; set; }
    public List<PastEducationInput> PastEducation { get; set; } = [];

    // Values of the extra fields, by field ID.
    public Dictionary<string, string?> Extra { get; set; } = [];

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Signature")]
    public IFormFile? Signature { get; set; }

    public Guid? CopiedFromId { get; set; }
    public bool ConfirmDuplicate { get; set; }

    public const string MobilePattern = @"^\+?[0-9][0-9 -]{6,13}$";
}

public sealed class AddressInput
{
    [StringLength(300, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "House, street and area")]
    public string? AddressLines { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Village or city")]
    public string? VillageOrCity { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Taluka")]
    public string? Taluka { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "District")]
    public string? District { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "State")]
    public string? State { get; set; }

    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Write the PIN code as 6 digits."), Display(Name = "PIN code")]
    public string? PinCode { get; set; }

    public bool IsEmpty => new[] { AddressLines, VillageOrCity, Taluka, District, State, PinCode }.All(string.IsNullOrWhiteSpace);
}

public sealed class GuardianInput
{
    public Guid? Id { get; set; }

    [StringLength(200, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string? Name { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Relation")]
    public string? Relation { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Occupation")]
    public string? Occupation { get; set; }

    [Range(0, 999999999999, ErrorMessage = ValidationMessages.Range), Display(Name = "Annual income")]
    public decimal? AnnualIncome { get; set; }

    [RegularExpression(StudentInput.MobilePattern, ErrorMessage = ValidationMessages.Phone), Display(Name = "Mobile number")]
    public string? Mobile { get; set; }

    public bool IsEmpty => new[] { Name, Relation, Occupation, Mobile }.All(string.IsNullOrWhiteSpace) && AnnualIncome is null;
}

public sealed class PastEducationInput : IValidatableObject
{
    public Guid? Id { get; set; }

    [StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Exam")]
    public string? Exam { get; set; }

    [StringLength(200, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Board or university")]
    public string? BoardOrUniversity { get; set; }

    [StringLength(200, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Previous school or college")]
    public string? PreviousInstitution { get; set; }

    [Range(1, 12, ErrorMessage = ValidationMessages.Range), Display(Name = "Month of passing")]
    public int? PassingMonth { get; set; }

    [Range(1950, 2100, ErrorMessage = ValidationMessages.Range), Display(Name = "Year of passing")]
    public int? PassingYear { get; set; }

    [StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Seat number")]
    public string? SeatNumber { get; set; }

    [Range(0, 99999, ErrorMessage = ValidationMessages.Range), Display(Name = "Marks")]
    public decimal? Marks { get; set; }

    [Range(1, 99999, ErrorMessage = ValidationMessages.Range), Display(Name = "Maximum marks")]
    public decimal? MaximumMarks { get; set; }

    [StringLength(20, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Grade")]
    public string? Grade { get; set; }

    public bool IsEmpty => new[] { Exam, BoardOrUniversity, PreviousInstitution, SeatNumber, Grade }.All(string.IsNullOrWhiteSpace) &&
        PassingMonth is null && PassingYear is null && Marks is null && MaximumMarks is null;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Marks > MaximumMarks)
        {
            var localizer = validationContext.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>>();
            yield return new ValidationResult(localizer["Marks cannot be more than the maximum marks."], [nameof(Marks)]);
        }
    }
}

public sealed class CancelAdmissionInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(500, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Reason for cancelling")]
    public string Reason { get; set; } = "";
}

// Name and Year are names of query values, so keep them short.
public sealed class StudentSearch
{
    public const int PageSize = 50;

    public string? Q { get; set; }

    // Empty for the year being viewed, "all" for every year.
    public string? Year { get; set; }
    public Guid? Programme { get; set; }
    public Guid? Level { get; set; }
    public Guid? Section { get; set; }
    public string? Category { get; set; }
    public Gender? Gender { get; set; }
    public StudentStatus? Status { get; set; }
    public int Page { get; set; } = 1;
}

// No caste, religion or income here: accountants see this list too.
public sealed record StudentListItem(
    Guid Id, string FirstName, string? MiddleName, string? LastName, string? RegionalName, DateOnly? DateOfBirth, string? Mobile,
    string? EnrolmentNumber, string? Year, string? Programme, string? Level, string? Section, StudentStatus Status)
{
    public string FullName => string.Join(' ', new[] { FirstName, MiddleName, LastName }.Where(n => !string.IsNullOrEmpty(n)));
}

public sealed record StudentListPage(
    IReadOnlyList<StudentListItem> Students, int Total, StudentSearch Search, YearSwitcher Years, Guid? YearId,
    IReadOnlyList<Programme> Programmes, IReadOnlyList<Section> Sections, IReadOnlyList<string> Categories, bool CanOpen)
{
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)StudentSearch.PageSize));
}

public sealed record StudentFormPage(
    Student? Student, StudentInput Input, AdmissionForm Form, ILookup<LookupList, string> Choices,
    IReadOnlyList<AcademicYear> Years, IReadOnlyList<Programme> Programmes, string? MaskedIdentityNumber,
    IReadOnlyList<StudentListItem> Matches);

public sealed record DocumentVersion(StudentDocument Document, string? UploadedBy, string? VerifiedBy);

public sealed record ChecklistItem(string DocumentType, bool IsUploaded, bool IsVerified);

public sealed record StudentPage(
    Student Student, string? MaskedIdentityNumber, AdmissionForm Form, IReadOnlyList<DocumentVersion> Documents,
    IReadOnlyList<ChecklistItem> Checklist, IReadOnlyList<string> DocumentTypes, IReadOnlyList<Enrolment> Enrolments);

public sealed record IdentityNumberPage(Guid StudentId, string Name, string Number);

// Key is the name of the input. Field is the English name of the field, which the controller translates into {0}.
public sealed record FieldError(string Key, string Message, string Field, params object[] Values);

// Errors with a saved student mean that the admission was kept as a draft. Matches mean that nothing was saved.
public sealed record StudentSaveResult(Student? Student, IReadOnlyList<FieldError> Errors, IReadOnlyList<StudentListItem> Matches, bool IsNotFound = false);
