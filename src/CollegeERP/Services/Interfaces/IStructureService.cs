using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IStructureService
{
    Task<IReadOnlyList<TermPattern>> GetPatternsAsync();

    // With their levels in order.
    Task<IReadOnlyList<Programme>> GetProgrammesAsync();
    Task<Programme?> GetProgrammeAsync(Guid id);
    Task<Level?> GetLevelAsync(Guid id);
    Task<IReadOnlyList<Section>> GetSectionsAsync(Guid yearId);

    Task<ServiceResult<TermPattern>> CreatePatternAsync(TermPatternInput input);
    Task<ServiceResult<TermPattern>> DeletePatternAsync(Guid id);
    Task<ServiceResult<Programme>> CreateProgrammeAsync(ProgrammeInput input);
    Task<ServiceResult<Programme>> UpdateProgrammeAsync(Guid id, ProgrammeInput input);
    Task<ServiceResult<Programme>> SetProgrammeActiveAsync(Guid id, bool active);
    Task<ServiceResult<Programme>> DeleteProgrammeAsync(Guid id);
    Task<ServiceResult<Level>> CreateLevelAsync(Guid programmeId, LevelInput input);
    Task<ServiceResult<Level>> UpdateLevelAsync(Guid id, LevelInput input);
    Task<ServiceResult<Level>> SetLevelActiveAsync(Guid id, bool active);
    Task<ServiceResult<Level>> DeleteLevelAsync(Guid id);
    Task<ServiceResult<Section>> CreateSectionAsync(Guid yearId, SectionInput input);
    Task<ServiceResult<Section>> DeleteSectionAsync(Guid id);
}
