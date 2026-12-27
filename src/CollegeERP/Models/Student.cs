using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Models;

public enum StudentStatus
{
    [Display(Name = "Draft")] Draft,
    [Display(Name = "Submitted")] Submitted,
    [Display(Name = "Cancelled")] Cancelled,
    [Display(Name = "Completed")] Completed,
    [Display(Name = "Left")] Left
}

public enum Gender
{
    [Display(Name = "Female")] Female,
    [Display(Name = "Male")] Male,
    [Display(Name = "Other")] Other
}

public enum AddressKind
{
    [Display(Name = "Permanent address")] Permanent,
    [Display(Name = "Current address")] Current
}

// Facts about the person. The class, roll number and subjects belong to a yearly enrolment.
// A draft may hold only a first name, so the other fields are checked when the admission is submitted.
// Category, religion and similar values are stored as text, so they stay when the list they came from changes.
public sealed class Student : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public StudentStatus Status { get; set; }
    [MaxLength(500)] public string? CancelReason { get; set; }

    // Only for a student who left or completed.
    public DateOnly? LeavingDate { get; set; }
    [MaxLength(500)] public string? LeavingReason { get; set; }

    // Issued with the first enrolment and never changed.
    [MaxLength(120)] public string? EnrolmentNumber { get; set; }

    // The year and level the student asks to join. The class itself comes with the enrolment.
    public Guid? AdmissionYearId { get; set; }
    public AcademicYear? AdmissionYear { get; init; }
    public Guid? LevelId { get; set; }
    public Level? Level { get; init; }

    [MaxLength(100)] public required string FirstName { get; set; }
    [MaxLength(100)] public string? MiddleName { get; set; }
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(300)] public string? RegionalName { get; set; }
    [MaxLength(300)] public string? HusbandName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    [MaxLength(15)] public string? Mobile { get; set; }
    [MaxLength(100)] public string? BloodGroup { get; set; }
    [MaxLength(100)] public string? Category { get; set; }
    [MaxLength(100)] public string? Religion { get; set; }
    [MaxLength(100)] public string? Caste { get; set; }

    // Set both only through IIdentityNumberProtector.
    [MaxLength(300)] public string? EncryptedIdentityNumber { get; set; }
    [MaxLength(64)] public string? IdentityNumberHash { get; set; }

    public Guid? PhotoFileId { get; set; }
    public Guid? SignatureFileId { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public string FullName => string.Join(' ', new[] { FirstName, MiddleName, LastName }.Where(n => !string.IsNullOrEmpty(n)));

    public List<StudentAddress> Addresses { get; } = [];
    public List<StudentGuardian> Guardians { get; } = [];
    public List<StudentReservation> Reservations { get; } = [];
    public List<PastEducation> PastEducation { get; } = [];
    public List<StudentCustomValue> CustomValues { get; } = [];
    public List<StudentDocument> Documents { get; } = [];
    public List<Enrolment> Enrolments { get; } = [];
}

public interface IStudentOwned : IInstitutionOwned
{
    Guid StudentId { get; set; }
}

public sealed class StudentAddress : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    public AddressKind AddressKind { get; set; }
    [MaxLength(300)] public string? AddressLines { get; set; }
    [MaxLength(100)] public string? VillageOrCity { get; set; }
    [MaxLength(100)] public string? Taluka { get; set; }
    [MaxLength(100)] public string? District { get; set; }
    [MaxLength(100)] public string? State { get; set; }
    [MaxLength(10)] public string? PinCode { get; set; }
}

public sealed class StudentGuardian : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    [MaxLength(200)] public required string Name { get; set; }
    [MaxLength(100)] public string? Relation { get; set; }
    [MaxLength(100)] public string? Occupation { get; set; }
    [Precision(14, 2)] public decimal? AnnualIncome { get; set; }
    [MaxLength(15)] public string? Mobile { get; set; }
    public bool IsMainContact { get; set; }
}

public sealed class StudentReservation : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    [MaxLength(100)] public required string Reservation { get; set; }
}

public sealed class PastEducation : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    [MaxLength(100)] public required string Exam { get; set; }
    [MaxLength(200)] public string? BoardOrUniversity { get; set; }
    [MaxLength(200)] public string? PreviousInstitution { get; set; }
    public int? PassingMonth { get; set; }
    public int? PassingYear { get; set; }
    [MaxLength(50)] public string? SeatNumber { get; set; }
    [Precision(8, 2)] public decimal? Marks { get; set; }
    [Precision(8, 2)] public decimal? MaximumMarks { get; set; }
    [MaxLength(20)] public string? Grade { get; set; }

    // Calculated, so it can never disagree with the marks.
    public decimal? Percentage => Marks is { } marks && MaximumMarks is > 0 and { } maximum
        ? Math.Round(marks * 100 / maximum, 2, MidpointRounding.AwayFromZero)
        : null;
}

// Dates are stored as yyyy-MM-dd, numbers with a decimal point, and yes or no as Yes or No.
public sealed class StudentCustomValue : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    public Guid CustomFieldId { get; init; }
    public CustomField? CustomField { get; init; }
    [MaxLength(500)] public required string Value { get; set; }
}

public sealed class StudentDocument : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    [MaxLength(100)] public required string DocumentType { get; init; }
    public Guid FileId { get; init; }
    public StoredFile? File { get; init; }
    [MaxLength(450)] public string? VerifiedBy { get; set; }
    public DateTime? VerifiedUtc { get; set; }

    // Set when a newer file took its place. The earlier one stays in the history.
    public DateTime? ReplacedUtc { get; set; }
}
