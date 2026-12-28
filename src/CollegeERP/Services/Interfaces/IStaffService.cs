using CollegeERP.Models;

namespace CollegeERP.Services;

// Every method works only on staff of the signed-in administrator's own institution.
public interface IStaffService
{
    Task<IReadOnlyList<StaffListItem>> GetAllAsync();
    Task<StaffPage?> GetAsync(Guid id);

    // The logins that can be linked to this person, or to a new one.
    Task<IReadOnlyList<UserChoice>> GetAvailableUsersAsync(Guid? id);

    // Without an ID, adds a person.
    Task<ServiceResult<StaffProfile>> SaveAsync(Guid? id, StaffInput input);
    Task<ServiceResult<StaffDocument>> UploadAsync(Guid id, StaffDocumentType? type, IFormFile? file);
    Task<OpenedFile?> OpenAsync(Guid id, Guid documentId);
}
