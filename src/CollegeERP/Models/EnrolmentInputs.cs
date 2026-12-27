using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public sealed class NumberFormatInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Format")]
    public string Pattern { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Range(1, 8, ErrorMessage = ValidationMessages.Range), Display(Name = "Digits of the running number")]
    public int? Digits { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Range(1, 99999999, ErrorMessage = ValidationMessages.Range), Display(Name = "First number")]
    public int? StartNumber { get; set; }

    [Display(Name = "Start again from the first number")]
    public ResetRule ResetRule { get; set; }
}

public sealed class SubjectInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(20, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Code")]
    public string Code { get; set; } = "";

    [Display(Name = "Kind")]
    public SubjectKind Kind { get; set; }
}

public enum SubjectUse
{
    [Display(Name = "Not in this group")] No,
    [Display(Name = "Compulsory")] Compulsory,
    [Display(Name = "Optional")] Optional
}

public sealed class SubjectGroupInput
{
    [Display(Name = "Level")]
    public Guid? LevelId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Range(0, 50, ErrorMessage = ValidationMessages.Range), Display(Name = "Fewest optional subjects")]
    public int? ChooseMin { get; set; } = 0;

    [Required(ErrorMessage = ValidationMessages.Required), Range(0, 50, ErrorMessage = ValidationMessages.Range), Display(Name = "Most optional subjects")]
    public int? ChooseMax { get; set; } = 0;

    public Dictionary<Guid, SubjectUse> Subjects { get; set; } = [];
}

// A level, or a level and a section, in one value of a select.
public sealed record ClassPlace(Guid LevelId, Guid? SectionId)
{
    public override string ToString() => SectionId is null ? LevelId.ToString() : $"{LevelId}_{SectionId}";

    public static ClassPlace? Read(string? text)
    {
        var parts = (text ?? "").Split('_');
        return !Guid.TryParse(parts[0], out var level) || parts.Length > 2 ? null
            : parts.Length == 1 ? new ClassPlace(level, null)
            : Guid.TryParse(parts[1], out var section) ? new ClassPlace(level, section) : null;
    }
}

public sealed class EnrolmentInput
{
    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Level")]
    public string? Place { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Admission date")]
    public DateOnly? AdmissionDate { get; set; }

    [Range(1, 99999, ErrorMessage = ValidationMessages.Range), Display(Name = "Roll number")]
    public int? RollNumber { get; set; }

    [StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Form number")]
    public string? FormNumber { get; set; }

    [StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "University or board number")]
    public string? UniversityNumber { get; set; }

    public bool ConfirmFull { get; set; }
}

public sealed record NumberFormatPage(NumberFormatInput Input, string? Sample);

public sealed record SubjectsPage(IReadOnlyList<Subject> Subjects, SubjectInput New);

public sealed record SubjectGroupsPage(YearSwitcher Years, IReadOnlyList<SubjectGroup> Groups);

public sealed record SubjectGroupPage(
    SubjectGroup? Group, AcademicYear Year, SubjectGroupInput Input, IReadOnlyList<Subject> Subjects, IReadOnlyList<Programme> Programmes);

// Students counts the students in this place. The place without a section is there only when the level needs it.
public sealed record ClassItem(ClassPlace Place, string Programme, string Level, string? Section, int? Capacity, int Students)
{
    public string Name => Section is null ? $"{Programme} – {Level}" : $"{Programme} – {Level} – {Section}";
    public bool IsFull => Capacity <= Students;
}

public sealed record ClassesPage(YearSwitcher Years, IReadOnlyList<ClassItem> Classes);

public sealed record ClassPage(
    AcademicYear Year, ClassItem Class, IReadOnlyList<Enrolment> Enrolments, IReadOnlyList<SubjectGroup> Groups,
    IReadOnlyDictionary<Guid, string?> RollNumbers);

public sealed record EnrolmentPage(
    Student Student, Enrolment? Enrolment, AcademicYear Year, IReadOnlyList<AcademicYear> Years, EnrolmentInput Input,
    IReadOnlyList<ClassItem> Classes, IReadOnlyList<SubjectGroup> Groups, bool AskFull);
