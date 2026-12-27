using CollegeERP.Models;

namespace CollegeERP.Services;

public interface ISubjectService
{
    Task<IReadOnlyList<Subject>> GetSubjectsAsync();
    Task<ServiceResult<Subject>> CreateAsync(SubjectInput input);
    Task<ServiceResult<Subject>> SetActiveAsync(Guid id, bool active);
    Task<ServiceResult<Subject>> DeleteAsync(Guid id);

    // With their subjects. Without a level: the groups of every level.
    Task<IReadOnlyList<SubjectGroup>> GetGroupsAsync(Guid yearId, Guid? levelId = null);
    Task<SubjectGroup?> GetGroupAsync(Guid id);

    // Without an ID: a new group in this year.
    Task<ServiceResult<SubjectGroup>> SaveGroupAsync(Guid? id, Guid yearId, SubjectGroupInput input);
    Task<ServiceResult<SubjectGroup>> DeleteGroupAsync(Guid id);
}
