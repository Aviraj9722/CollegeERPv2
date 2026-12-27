using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IStudentService
{
    Task<StudentListPage> SearchAsync(StudentSearch search, bool canOpen);

    // With every part, for showing and editing.
    Task<Student?> GetAsync(Guid id);

    // The form for a new student (null), or one started from an earlier student.
    Task<StudentFormPage?> GetFormAsync(Guid? id, Guid? copyFrom = null);

    // What still has to be filled in before the admission can be submitted.
    Task<IReadOnlyList<FieldError>> GetMissingAsync(Guid id);

    // The same form again, with what the person typed.
    Task<StudentFormPage?> GetFormAsync(Guid? id, StudentInput input, IReadOnlyList<StudentListItem> matches);

    // A submission with missing fields is kept as a draft, so nothing that was entered is lost.
    Task<StudentSaveResult> SaveAsync(Guid? id, StudentInput input, bool submit);

    Task<ServiceResult<Student>> CancelAsync(Guid id, string reason);

    // The full number. The history records who looked at it.
    Task<ServiceResult<IdentityNumberPage>> RevealIdentityNumberAsync(Guid id);
}
