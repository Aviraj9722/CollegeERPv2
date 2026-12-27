using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// One class moved to the next year. It can be undone while nothing depends on the new enrolments.
public sealed class PromotionBatch : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid FromYearId { get; init; }
    public AcademicYear? FromYear { get; init; }

    // Empty when all students of the class completed or left.
    public Guid? ToYearId { get; init; }
    public AcademicYear? ToYear { get; init; }
    public Guid LevelId { get; init; }
    public Level? Level { get; init; }

    // Empty for the whole level.
    public Guid? SectionId { get; init; }
    public Section? Section { get; init; }
    [MaxLength(450)] public string? MadeBy { get; init; }
    public DateTime MadeUtc { get; init; } = DateTime.UtcNow;
}

public sealed class PromotionInput
{
    public const string NoSection = "none";

    public Guid? ToYearId { get; set; }

    // By enrolment ID. Empty for a student the office decides about later.
    public Dictionary<Guid, string?> Outcomes { get; set; } = [];

    // The new section of the promoted students, by the ID of their old section or NoSection.
    public Dictionary<string, Guid?> Sections { get; set; } = [];

    [Display(Name = "Date of leaving or completing")]
    public DateOnly? LeavingDate { get; set; }

    [StringLength(500, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Reason for leaving")]
    public string? LeavingReason { get; set; }

    public bool ConfirmFull { get; set; }
}

public sealed class LeavingInput
{
    // Left or Completed.
    [Display(Name = "Outcome")]
    public StudentStatus Status { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Date of leaving or completing")]
    public DateOnly? Date { get; set; }

    [StringLength(500, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Reason for leaving")]
    public string? Reason { get; set; }
}

// Next is empty for a final level, and when no higher level exists. IsEnrolled: already has a place in the new year.
public sealed record PromotionStudent(Enrolment Enrolment, bool IsEnrolled);

public sealed record PromotionPlan(
    AcademicYear From, Level Level, Section? Section, IReadOnlyList<AcademicYear> LaterYears, AcademicYear? To, Level? Next,
    IReadOnlyList<PromotionStudent> Students, IReadOnlyList<Section> NewSections)
{
    public IReadOnlyList<EnrolmentOutcome> Choices { get; } =
    [
        .. To is null || Next is null ? Array.Empty<EnrolmentOutcome>() : [EnrolmentOutcome.Promoted, EnrolmentOutcome.PromotedWithPending],
        .. To is null ? Array.Empty<EnrolmentOutcome>() : [EnrolmentOutcome.Repeating],
        EnrolmentOutcome.Completed, EnrolmentOutcome.Left
    ];

    public IReadOnlyList<Section?> OldSections => Students.Where(s => !s.IsEnrolled).Select(s => s.Enrolment.Section).DistinctBy(s => s?.Id).OrderBy(s => s?.Name).ToList();
}

public sealed record PromotionPage(PromotionPlan Plan, PromotionInput Input, bool AskFull);

public sealed record PromotionBatchItem(PromotionBatch Batch, string? MadeBy, IReadOnlyList<(EnrolmentOutcome Outcome, int Count)> Outcomes);

public sealed record PromotionsPage(YearSwitcher Years, IReadOnlyList<(Level Level, int Students)> Levels, IReadOnlyList<PromotionBatchItem> Batches);
