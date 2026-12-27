using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// How the year of a student ended. The office decides it, also when results suggest something else.
public enum EnrolmentOutcome
{
    [Display(Name = "Studying")] Studying,
    [Display(Name = "Promoted")] Promoted,
    [Display(Name = "Promoted with pending subjects")] PromotedWithPending,
    [Display(Name = "Repeating")] Repeating,
    [Display(Name = "Completed")] Completed,
    [Display(Name = "Left")] Left
}

// The place of a student in one academic year. Attendance, results and fees refer to this and not to the student.
public sealed class Enrolment : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    public Student? Student { get; init; }
    public Guid AcademicYearId { get; init; }
    public AcademicYear? AcademicYear { get; init; }

    // Always the programme of the level. Kept here so the database can refuse a second enrolment in the same programme and year.
    public Guid ProgrammeId { get; set; }
    public Guid LevelId { get; set; }
    public Level? Level { get; init; }
    public Guid? SectionId { get; set; }
    public Section? Section { get; init; }

    // Belongs to the class of this year and may be reassigned. The enrolment number of the student never changes.
    public int? RollNumber { get; set; }
    [MaxLength(50)] public string? FormNumber { get; set; }
    [MaxLength(50)] public string? UniversityNumber { get; set; }
    public DateOnly AdmissionDate { get; set; }
    public Guid? SubjectGroupId { get; set; }
    public SubjectGroup? SubjectGroup { get; init; }
    public List<EnrolmentSubject> Subjects { get; } = [];

    // Two people deciding at the same moment must not overwrite each other.
    [ConcurrencyCheck] public EnrolmentOutcome Outcome { get; set; }

    // The promotion that decided the outcome, and the one that made this enrolment. Both are needed to undo it.
    public Guid? OutcomeBatchId { get; set; }
    public Guid? CreatedBatchId { get; init; }
}

public sealed class EnrolmentSubject : IStudentOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid StudentId { get; set; }
    public Guid EnrolmentId { get; init; }
    public Guid SubjectId { get; init; }
    public Subject? Subject { get; init; }
    public bool IsOptional { get; set; }
}

public enum RollOrder
{
    [Display(Name = "By name")] Name,
    [Display(Name = "By admission date")] AdmissionDate,
    [Display(Name = "By enrolment number")] EnrolmentNumber
}
