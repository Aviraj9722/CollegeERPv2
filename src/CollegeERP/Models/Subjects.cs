using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public enum SubjectKind
{
    [Display(Name = "Theory")] Theory,
    [Display(Name = "Practical")] Practical,
    [Display(Name = "Theory and practical")] Both
}

public sealed class Subject : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(20)] public required string Code { get; set; }
    public SubjectKind Kind { get; set; }
    public bool IsActive { get; set; } = true;
}

// The subjects of a level in one year. Students take every compulsory one and ChooseMin to ChooseMax optional ones.
public sealed class SubjectGroup : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid AcademicYearId { get; init; }
    public AcademicYear? AcademicYear { get; init; }
    public Guid LevelId { get; init; }
    public Level? Level { get; init; }
    [MaxLength(100)] public required string Name { get; set; }
    public int ChooseMin { get; set; }
    public int ChooseMax { get; set; }
    public List<SubjectGroupItem> Items { get; } = [];
}

public sealed class SubjectGroupItem : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    public Guid SubjectGroupId { get; init; }
    public Guid SubjectId { get; init; }
    public Subject? Subject { get; init; }
    public bool IsCompulsory { get; set; }
}
