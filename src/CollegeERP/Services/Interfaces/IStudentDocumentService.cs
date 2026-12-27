using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IStudentDocumentService
{
    // Newest first, with the versions that were replaced.
    Task<IReadOnlyList<DocumentVersion>> GetAllAsync(Guid studentId);
    Task<IReadOnlyList<ChecklistItem>> GetChecklistAsync(Student student);
    Task<ServiceResult<StudentDocument>> UploadAsync(Guid studentId, string? documentType, IFormFile? file);
    Task<ServiceResult<StudentDocument>> ReplaceAsync(Guid studentId, Guid documentId, IFormFile? file);
    Task<ServiceResult<StudentDocument>> VerifyAsync(Guid studentId, Guid documentId);
    Task<OpenedFile?> OpenAsync(Guid studentId, Guid documentId);
}
