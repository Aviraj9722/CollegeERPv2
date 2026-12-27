using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// The change that needs another kind of number adds it here.
public enum NumberPurpose
{
    [Display(Name = "Enrolment number")] EnrolmentNumber
}

public enum ResetRule
{
    [Display(Name = "Each academic year")] AcademicYear,
    [Display(Name = "Each financial year, from April")] FinancialYear,
    [Display(Name = "Never")] Never
}

// The format of one kind of number. See NumberFormat for the parts of a pattern.
public sealed class NumberSeries : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public NumberPurpose Purpose { get; init; }
    [MaxLength(50)] public required string Pattern { get; set; }
    public int Digits { get; set; }
    public int StartNumber { get; set; } = 1;
    public ResetRule ResetRule { get; set; }
}

// The last number used in one period. A separate row for each period, because the office may still work on last year.
public sealed class NumberCounter : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public NumberPurpose Purpose { get; init; }
    [MaxLength(10)] public required string Period { get; init; }

    // Two saves at the same moment: the second one finds another value here and takes the next number.
    [ConcurrencyCheck] public int LastNumber { get; set; }
}
