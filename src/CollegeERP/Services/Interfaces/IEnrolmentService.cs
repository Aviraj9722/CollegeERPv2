using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IEnrolmentService
{
    // Newest year first.
    Task<IReadOnlyList<Enrolment>> GetHistoryAsync(Guid studentId);
    Task<Enrolment?> GetAsync(Guid id);

    // everyPlace: also "no section" of levels that have sections, for choosing a place.
    Task<IReadOnlyList<ClassItem>> GetClassesAsync(Guid yearId, bool everyPlace = false);

    // Also the students who left during the year, at the end.
    Task<IReadOnlyList<Enrolment>> GetStudentsAsync(Guid yearId, ClassPlace place);

    // Fails with ValidationMessages.SectionFull when the section is full and the input does not confirm it.
    Task<ServiceResult<Enrolment>> EnrolAsync(Guid studentId, Guid yearId, EnrolmentInput input);
    Task<ServiceResult<Enrolment>> UpdateAsync(Guid id, EnrolmentInput input);

    Task<ServiceResult<object>> SetRollNumbersAsync(Guid yearId, ClassPlace place, IReadOnlyDictionary<Guid, int?> numbers);
    Task<ServiceResult<object>> AssignRollNumbersAsync(Guid yearId, ClassPlace place, RollOrder order);

    // Gives the compulsory subjects to everyone in the class. Optional ones that are also in this group are kept.
    Task<ServiceResult<SubjectGroup>> ApplyGroupAsync(Guid yearId, ClassPlace place, Guid groupId);
    Task<ServiceResult<Enrolment>> SetSubjectsAsync(Guid id, Guid groupId, IReadOnlyCollection<Guid> optional);
}
