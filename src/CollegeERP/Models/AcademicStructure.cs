using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// One structure for every kind of school and college: programme, level, section and term.
public sealed class AcademicYear : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(50)] public required string Name { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsClosed { get; set; }
    [MaxLength(500)] public string? ReopenReason { get; set; }

    // The numbers of the days of the week, where 0 is Sunday. Monday to Saturday unless the institution changes it.
    [MaxLength(7)] public string WorkingDays { get; set; } = "123456";

    public bool WorksOn(DayOfWeek day) => WorkingDays.Contains((char)('0' + (int)day));
}

public enum CalendarDayKind
{
    [Display(Name = "Holiday")] Holiday,
    [Display(Name = "Extra working day")] WorkingDay
}

// A date that differs from the usual week.
public sealed class CalendarDay : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid AcademicYearId { get; init; }
    public AcademicYear? AcademicYear { get; init; }
    public DateOnly Date { get; init; }
    public CalendarDayKind DayKind { get; init; }
    [MaxLength(100)] public required string Description { get; set; }
}

// How a programme divides its year, for example Semester with 2 terms.
public sealed class TermPattern : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(50)] public required string Name { get; set; }
    public int TermCount { get; set; }
}

public sealed class Term : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid AcademicYearId { get; init; }
    public AcademicYear? AcademicYear { get; init; }
    public Guid TermPatternId { get; init; }
    public TermPattern? TermPattern { get; init; }
    [MaxLength(80)] public required string Name { get; set; }
    public int Order { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}

public sealed class Programme : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(20)] public required string Code { get; set; }
    public Guid TermPatternId { get; set; }
    public TermPattern? TermPattern { get; init; }
    public bool IsActive { get; set; } = true;
    public List<Level> Levels { get; } = [];
}

public sealed class Level : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid ProgrammeId { get; init; }
    public Programme? Programme { get; init; }
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(20)] public string? Code { get; set; }
    public int Order { get; set; }
    public bool IsFinal { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Section : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid AcademicYearId { get; init; }
    public AcademicYear? AcademicYear { get; init; }
    public Guid LevelId { get; init; }
    public Level? Level { get; init; }
    [MaxLength(50)] public required string Name { get; set; }
    public int? Capacity { get; set; }
}
