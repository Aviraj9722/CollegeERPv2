using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IAcademicYearService
{
    Task<IReadOnlyList<AcademicYear>> GetAllAsync();
    Task<AcademicYear?> GetAsync(Guid id);
    Task<IReadOnlyList<Term>> GetTermsAsync(Guid yearId);

    // The year the person chose to look at, or else the current one.
    Task<YearSwitcher> GetSwitcherAsync();

    Task<ServiceResult<AcademicYear>> CreateAsync(YearInput input);
    Task<ServiceResult<AcademicYear>> UpdateAsync(Guid id, YearInput input);
    Task<ServiceResult<AcademicYear>> UpdateTermsAsync(Guid yearId, IReadOnlyList<TermInput> terms);
    Task<ServiceResult<AcademicYear>> MakeCurrentAsync(Guid id);
    Task<ServiceResult<AcademicYear>> CloseAsync(Guid id);
    Task<ServiceResult<AcademicYear>> ReopenAsync(Guid id, string reason);

    // Adds the sections and subject groups of another year. What this year already has stays as it is.
    Task<ServiceResult<YearCopy>> CopyFromAsync(Guid id, Guid fromId);

    // Holidays and extra working days, in the order of the dates.
    Task<IReadOnlyList<CalendarDay>> GetCalendarAsync(Guid yearId);
    Task<ServiceResult<AcademicYear>> SetWorkingDaysAsync(Guid yearId, IReadOnlyCollection<DayOfWeek> days);
    // Up to LastDate, or for one date.
    Task<ServiceResult<AcademicYear>> AddCalendarDaysAsync(Guid yearId, CalendarDayInput input);
    Task<ServiceResult<AcademicYear>> DeleteCalendarDayAsync(Guid yearId, Guid dayId);

    // Empty when no academic year has this date.
    Task<DayStatus?> GetDayAsync(DateOnly date);
}
