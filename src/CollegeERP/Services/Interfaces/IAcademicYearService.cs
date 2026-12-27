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
}
