using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IPromotionService
{
    // Levels of the year with students who have no outcome yet.
    Task<IReadOnlyList<(Level Level, int Students)>> GetLevelsAsync(Guid yearId);
    Task<IReadOnlyList<PromotionBatchItem>> GetBatchesAsync(Guid fromYearId);

    // sectionId: empty for the whole level. Null when one of the records does not exist.
    Task<PromotionPlan?> GetPlanAsync(Guid fromYearId, Guid levelId, Guid? sectionId, Guid? toYearId);

    // Saves the outcome of every student and the new enrolments, or nothing.
    // Fails with ValidationMessages.SectionWouldBeFull when a section gets too many students and the input does not confirm it.
    Task<ServiceResult<PromotionBatch>> PromoteAsync(Guid fromYearId, Guid levelId, Guid? sectionId, PromotionInput input);
    Task<ServiceResult<PromotionBatch>> UndoAsync(Guid batchId);

    // The student leaves the institution, or completes, outside a promotion.
    Task<ServiceResult<Student>> LeaveAsync(Guid studentId, LeavingInput input);

    // For a leaving or completion that was recorded by mistake.
    Task<ServiceResult<Student>> UndoLeavingAsync(Guid studentId);
}
