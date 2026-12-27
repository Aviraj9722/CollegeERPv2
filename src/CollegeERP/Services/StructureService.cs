using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class StructureService(AppDbContext db) : IStructureService
{
    private const string Exists = ValidationMessages.AlreadyExists;
    private const string InUse = ValidationMessages.InUse;

    public async Task<IReadOnlyList<TermPattern>> GetPatternsAsync() => await db.TermPatterns.OrderBy(p => p.Name).ToListAsync();

    public async Task<IReadOnlyList<Programme>> GetProgrammesAsync() =>
        await db.Programmes.Include(p => p.TermPattern).Include(p => p.Levels.OrderBy(l => l.Order).ThenBy(l => l.Name))
            .OrderBy(p => p.Name).ToListAsync();

    public Task<Programme?> GetProgrammeAsync(Guid id) =>
        db.Programmes.Include(p => p.TermPattern).Include(p => p.Levels.OrderBy(l => l.Order).ThenBy(l => l.Name)).FirstOrDefaultAsync(p => p.Id == id);

    public Task<Level?> GetLevelAsync(Guid id) => db.Levels.Include(l => l.Programme).FirstOrDefaultAsync(l => l.Id == id);

    public async Task<IReadOnlyList<Section>> GetSectionsAsync(Guid yearId) =>
        await db.Sections.Include(s => s.Level!.Programme).Where(s => s.AcademicYearId == yearId)
            .OrderBy(s => s.Level!.Programme!.Name).ThenBy(s => s.Level!.Order).ThenBy(s => s.Name).ToListAsync();

    public async Task<ServiceResult<TermPattern>> CreatePatternAsync(TermPatternInput input)
    {
        var name = input.Name.Trim();
        if ((await db.TermPatterns.Select(p => p.Name).ToListAsync()).Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<TermPattern>.Fail(Exists, name);
        }

        var pattern = new TermPattern { Name = name, TermCount = input.TermCount!.Value };
        db.TermPatterns.Add(pattern);
        foreach (var year in await db.AcademicYears.Where(y => !y.IsClosed).ToListAsync())
        {
            db.Terms.AddRange(AcademicYearService.CreateTerms(year, pattern));
        }

        await db.SaveChangesAsync();
        return ServiceResult<TermPattern>.Ok(pattern);
    }

    public async Task<ServiceResult<TermPattern>> DeletePatternAsync(Guid id)
    {
        if (await db.TermPatterns.FirstOrDefaultAsync(p => p.Id == id) is not { } pattern)
        {
            return ServiceResult<TermPattern>.NotFound();
        }

        // Terms of a closed year must stay as they were.
        if (await db.Programmes.AnyAsync(p => p.TermPatternId == id) ||
            await db.Terms.AnyAsync(t => t.TermPatternId == id && t.AcademicYear!.IsClosed))
        {
            return ServiceResult<TermPattern>.Fail("{0} is in use, so it cannot be deleted.", pattern.Name);
        }

        db.Terms.RemoveRange(await db.Terms.Where(t => t.TermPatternId == id).ToListAsync());
        db.TermPatterns.Remove(pattern);
        await db.SaveChangesAsync();
        return ServiceResult<TermPattern>.Ok(pattern);
    }

    public async Task<ServiceResult<Programme>> CreateProgrammeAsync(ProgrammeInput input)
    {
        var programme = new Programme { Name = input.Name.Trim(), Code = input.Code.Trim(), TermPatternId = input.TermPatternId!.Value };
        if (await CheckAsync(programme.Id, input) is { } problem)
        {
            return problem;
        }

        db.Programmes.Add(programme);
        await db.SaveChangesAsync();
        return ServiceResult<Programme>.Ok(programme);
    }

    public async Task<ServiceResult<Programme>> UpdateProgrammeAsync(Guid id, ProgrammeInput input)
    {
        if (await db.Programmes.FirstOrDefaultAsync(p => p.Id == id) is not { } programme)
        {
            return ServiceResult<Programme>.NotFound();
        }

        if (await CheckAsync(id, input) is { } problem)
        {
            return problem;
        }

        (programme.Name, programme.Code, programme.TermPatternId) = (input.Name.Trim(), input.Code.Trim(), input.TermPatternId!.Value);
        await db.SaveChangesAsync();
        return ServiceResult<Programme>.Ok(programme);
    }

    public Task<ServiceResult<Programme>> SetProgrammeActiveAsync(Guid id, bool active) => ChangeAsync<Programme>(id, p => p.IsActive = active);

    public async Task<ServiceResult<Programme>> DeleteProgrammeAsync(Guid id)
    {
        if (await db.Programmes.FirstOrDefaultAsync(p => p.Id == id) is not { } programme)
        {
            return ServiceResult<Programme>.NotFound();
        }

        return await db.Levels.AnyAsync(l => l.ProgrammeId == id) || await db.RequiredDocuments.AnyAsync(d => d.ProgrammeId == id)
            ? ServiceResult<Programme>.Fail(InUse, programme.Name)
            : await DeleteAsync(programme);
    }

    public async Task<ServiceResult<Level>> CreateLevelAsync(Guid programmeId, LevelInput input)
    {
        if (!await db.Programmes.AnyAsync(p => p.Id == programmeId))
        {
            return ServiceResult<Level>.NotFound();
        }

        var level = new Level { ProgrammeId = programmeId, Name = "" };
        if (await HasLevelAsync(level, input.Name))
        {
            return ServiceResult<Level>.Fail(Exists, input.Name.Trim());
        }

        Apply(level, input);
        db.Levels.Add(level);
        await db.SaveChangesAsync();
        return ServiceResult<Level>.Ok(level);
    }

    public async Task<ServiceResult<Level>> UpdateLevelAsync(Guid id, LevelInput input)
    {
        if (await db.Levels.FirstOrDefaultAsync(l => l.Id == id) is not { } level)
        {
            return ServiceResult<Level>.NotFound();
        }

        if (await HasLevelAsync(level, input.Name))
        {
            return ServiceResult<Level>.Fail(Exists, input.Name.Trim());
        }

        Apply(level, input);
        await db.SaveChangesAsync();
        return ServiceResult<Level>.Ok(level);
    }

    public Task<ServiceResult<Level>> SetLevelActiveAsync(Guid id, bool active) => ChangeAsync<Level>(id, l => l.IsActive = active);

    public async Task<ServiceResult<Level>> DeleteLevelAsync(Guid id)
    {
        if (await db.Levels.FirstOrDefaultAsync(l => l.Id == id) is not { } level)
        {
            return ServiceResult<Level>.NotFound();
        }

        return await db.Sections.AnyAsync(s => s.LevelId == id) || await db.Students.AnyAsync(s => s.LevelId == id) ||
            await db.Enrolments.AnyAsync(e => e.LevelId == id) || await db.SubjectGroups.AnyAsync(g => g.LevelId == id)
            ? ServiceResult<Level>.Fail(InUse, level.Name)
            : await DeleteAsync(level);
    }

    public async Task<ServiceResult<Section>> CreateSectionAsync(Guid yearId, SectionInput input)
    {
        if (await db.AcademicYears.FirstOrDefaultAsync(y => y.Id == yearId) is not { } year || !await db.Levels.AnyAsync(l => l.Id == input.LevelId))
        {
            return ServiceResult<Section>.NotFound();
        }

        if (year.IsClosed)
        {
            return ServiceResult<Section>.Fail(AcademicYearService.ClosedMessage, year.Name);
        }

        var section = new Section { AcademicYearId = yearId, LevelId = input.LevelId!.Value, Name = input.Name.Trim(), Capacity = input.Capacity };
        var names = await db.Sections.Where(s => s.AcademicYearId == yearId && s.LevelId == section.LevelId).Select(s => s.Name).ToListAsync();
        if (names.Contains(section.Name, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<Section>.Fail(Exists, section.Name);
        }

        db.Sections.Add(section);
        await db.SaveChangesAsync();
        return ServiceResult<Section>.Ok(section);
    }

    public async Task<ServiceResult<Section>> DeleteSectionAsync(Guid id)
    {
        if (await db.Sections.Include(s => s.AcademicYear).FirstOrDefaultAsync(s => s.Id == id) is not { } section)
        {
            return ServiceResult<Section>.NotFound();
        }

        if (section.AcademicYear!.IsClosed)
        {
            return ServiceResult<Section>.Fail(AcademicYearService.ClosedMessage, section.AcademicYear.Name);
        }

        return await db.Enrolments.AnyAsync(e => e.SectionId == id)
            ? ServiceResult<Section>.Fail("{0} is in use, so it cannot be deleted.", section.Name)
            : await DeleteAsync(section);
    }

    private static void Apply(Level level, LevelInput input) =>
        (level.Name, level.Code, level.Order, level.IsFinal) = (input.Name.Trim(), input.Code?.Trim(), input.Order!.Value, input.IsFinal);

    private async Task<ServiceResult<Programme>?> CheckAsync(Guid id, ProgrammeInput input)
    {
        if (!await db.TermPatterns.AnyAsync(p => p.Id == input.TermPatternId))
        {
            return ServiceResult<Programme>.NotFound();
        }

        var codes = await db.Programmes.Where(p => p.Id != id).Select(p => p.Code).ToListAsync();
        return codes.Contains(input.Code.Trim(), StringComparer.OrdinalIgnoreCase)
            ? ServiceResult<Programme>.Fail("The code {0} is already taken.", input.Code.Trim())
            : null;
    }

    private async Task<bool> HasLevelAsync(Level level, string name)
    {
        var names = await db.Levels.Where(l => l.ProgrammeId == level.ProgrammeId && l.Id != level.Id).Select(l => l.Name).ToListAsync();
        return names.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    private async Task<ServiceResult<T>> ChangeAsync<T>(Guid id, Action<T> change) where T : class, IInstitutionOwned
    {
        if (await db.Set<T>().FirstOrDefaultAsync(e => e.Id == id) is not { } entity)
        {
            return ServiceResult<T>.NotFound();
        }

        change(entity);
        await db.SaveChangesAsync();
        return ServiceResult<T>.Ok(entity);
    }

    private async Task<ServiceResult<T>> DeleteAsync<T>(T entity) where T : class
    {
        db.Remove(entity);
        await db.SaveChangesAsync();
        return ServiceResult<T>.Ok(entity);
    }
}
