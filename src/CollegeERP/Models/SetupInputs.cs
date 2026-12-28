using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Models;

public sealed class YearInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Start date")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "End date")]
    public DateOnly? EndDate { get; set; }
}

public sealed class CalendarDayInput : IValidatableObject
{
    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Date")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Last date")]
    public DateOnly? LastDate { get; set; }

    [Display(Name = "Kind"), EnumDataType(typeof(CalendarDayKind), ErrorMessage = ValidationMessages.ChooseFromList)]
    public CalendarDayKind DayKind { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Description")]
    public string Description { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (LastDate < Date)
        {
            var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();
            yield return new ValidationResult(localizer["The last date cannot be before the first one."], [nameof(LastDate)]);
        }
    }
}

public sealed class ReopenInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(500, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "Reason for reopening")]
    public string Reason { get; set; } = "";
}

public sealed class TermInput
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(80, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Start date")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "End date")]
    public DateOnly? EndDate { get; set; }
}

public sealed class TermPatternInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Range(1, 12, ErrorMessage = ValidationMessages.Range), Display(Name = "Number of terms")]
    public int? TermCount { get; set; }
}

public sealed class ProgrammeInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(20, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Term pattern")]
    public Guid? TermPatternId { get; set; }
}

public sealed class LevelInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [StringLength(20, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Code")]
    public string? Code { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), Range(1, 100, ErrorMessage = ValidationMessages.Range), Display(Name = "Order")]
    public int? Order { get; set; }

    [Display(Name = "Final level")]
    public bool IsFinal { get; set; }
}

public sealed class SectionInput
{
    [Required(ErrorMessage = ValidationMessages.Required), Display(Name = "Level")]
    public Guid? LevelId { get; set; }

    [Required(ErrorMessage = ValidationMessages.Required), StringLength(50, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Name")]
    public string Name { get; set; } = "";

    [Range(1, 1000, ErrorMessage = ValidationMessages.Range), Display(Name = "Capacity")]
    public int? Capacity { get; set; }
}

public sealed class LookupInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(5000, ErrorMessage = ValidationMessages.MaxLength)]
    [Display(Name = "New values, one on each line")]
    public string Values { get; set; } = "";
}

public sealed class CustomFieldInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Field name")]
    public string Label { get; set; } = "";

    [Display(Name = "Kind")]
    public CustomFieldKind Kind { get; set; }

    [Display(Name = "Required")]
    public bool IsRequired { get; set; }

    [StringLength(2000, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Choices")]
    public string? Options { get; set; }
}

public sealed class RequiredDocumentInput
{
    [Required(ErrorMessage = ValidationMessages.Required), StringLength(100, ErrorMessage = ValidationMessages.MaxLength), Display(Name = "Document type")]
    public string DocumentType { get; set; } = "";

    [Display(Name = "Programme")]
    public Guid? ProgrammeId { get; set; }

    [Display(Name = "Category"), StringLength(100, ErrorMessage = ValidationMessages.MaxLength)]
    public string? Category { get; set; }
}

public sealed record YearsPage(IReadOnlyList<AcademicYear> Years, YearInput New);

// Others are the years to copy from.
public sealed record YearPage(AcademicYear Year, YearInput Input, IReadOnlyList<Term> Terms, IReadOnlyList<AcademicYear> Others);

public sealed record CalendarPage(AcademicYear Year, IReadOnlyList<CalendarDay> Days, CalendarDayInput New);

// Why a date is different, for example the name of a holiday. Empty for a usual day.
public sealed record DayStatus(bool IsWorkingDay, string? Description);

public sealed record YearCopy(AcademicYear From, int Sections, int SubjectGroups);

public sealed record YearSwitcher(IReadOnlyList<AcademicYear> Years, AcademicYear? Viewed);

public sealed record StructurePage(
    IReadOnlyList<TermPattern> Patterns, IReadOnlyList<Programme> Programmes, TermPatternInput NewPattern, ProgrammeInput NewProgramme);

public sealed record ProgrammePage(
    Programme Programme, ProgrammeInput Input, IReadOnlyList<TermPattern> Patterns, LevelInput NewLevel);

public sealed record LevelPage(Level Level, LevelInput Input);

public sealed record SectionsPage(AcademicYear? Year, IReadOnlyList<Section> Sections, IReadOnlyList<Programme> Programmes, SectionInput New);

public sealed record LookupPage(LookupList List, IReadOnlyList<LookupValue> Values, LookupInput New);

public sealed record RequiredDocumentsPage(
    IReadOnlyList<RequiredDocument> Documents, IReadOnlyList<Programme> Programmes,
    IReadOnlyList<string> DocumentTypes, IReadOnlyList<string> Categories, RequiredDocumentInput New);

public sealed record AdmissionFormPage(AdmissionForm Form, CustomFieldInput New);

// What the admission form of this institution looks like.
public sealed record AdmissionForm(IReadOnlyDictionary<AdmissionField, FieldRule> Rules, IReadOnlyList<CustomField> CustomFields)
{
    public bool Shows(AdmissionField field) => Rules[field] != FieldRule.Hidden;
    public bool Requires(AdmissionField field) => Rules[field] == FieldRule.Required;
}
