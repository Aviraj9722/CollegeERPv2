using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IModuleService
{
    // What the signed-in user may open: every module of the institution for an administrator, the ticked ones for staff.
    Task<IReadOnlyList<Module>> GetOpenAsync();

    // Built modules that are on for the institution.
    Task<IReadOnlyList<Module>> GetEnabledAsync(Guid institutionId);

    // Only for the platform admin.
    Task<ServiceResult<Institution>> SetEnabledAsync(Guid institutionId, IReadOnlyCollection<Module> modules);
}
