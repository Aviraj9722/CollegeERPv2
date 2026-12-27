using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class SubjectService(AppDbContext db) : ISubjectService
{
    public async Task<IReadOnlyList<Subject>> GetSubjectsAsync() => await db.Subjects.OrderBy(s => s.Name).ToListAsync();

    public async Task<ServiceResult<Subject>> CreateAsync(SubjectInput input)
    {
        var (name, code) = (input.Name.Trim(), input.Code.Trim());
        var codes = await db.Subjects.Select(s => s.Code).ToListAsync();
        if (codes.Contains(code, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<Subject>.Fail("The code {0} is already taken.", code);
        }

        var subject = new Subject { Name = name, Code = code, Kind = input.Kind };
        db.Subjects.Add(subject);
        await db.SaveChangesAsync();
        return ServiceResult<Subject>.Ok(subject);
    }

    public async Task<ServiceResult<Subject>> SetActiveAsync(Guid id, bool active)
    {
        if (await db.Subjects.FirstOrDefaultAsync(s => s.Id == id) is not { } subject)
        {
            return ServiceResult<Subject>.NotFound();
        }

        subject.IsActive = active;
        await db.SaveChangesAsync();
        return ServiceResult<Subject>.Ok(subject);
    }

    public async Task<ServiceResult<Subject>> DeleteAsync(Guid id)
    {
        if (await db.Subjects.FirstOrDefaultAsync(s => s.Id == id) is not { } subject)
        {
            return ServiceResult<Subject>.NotFound();
        }

        if (await db.SubjectGroupItems.AnyAsync(i => i.SubjectId == id) || await db.EnrolmentSubjects.AnyAsync(s => s.SubjectId == id))
        {
            return ServiceResult<Subject>.Fail(ValidationMessages.InUse, subject.Name);
        }

        db.Remove(subject);
        await db.SaveChangesAsync();
        return ServiceResult<Subject>.Ok(subject);
    }

    public async Task<IReadOnlyList<SubjectGroup>> GetGroupsAsync(Guid yearId, Guid? levelId = null) =>
        await db.SubjectGroups.Include(g => g.Items).ThenInclude(i => i.Subject).Include(g => g.Level!.Programme)
            .Where(g => g.AcademicYearId == yearId && (levelId == null || g.LevelId == levelId))
            .OrderBy(g => g.Level!.Programme!.Name).ThenBy(g => g.Level!.Order).ThenBy(g => g.Name).ToListAsync();

    public Task<SubjectGroup?> GetGroupAsync(Guid id) =>
        db.SubjectGroups.Include(g => g.Items).ThenInclude(i => i.Subject).Include(g => g.Level!.Programme).Include(g => g.AcademicYear)
            .FirstOrDefaultAsync(g => g.Id == id);

    public async Task<ServiceResult<SubjectGroup>> SaveGroupAsync(Guid? id, Guid yearId, SubjectGroupInput input)
    {
        var group = id is null ? null : await GetGroupAsync(id.Value);
        if (id is not null && group is null)
        {
            return ServiceResult<SubjectGroup>.NotFound();
        }

        var levelId = group?.LevelId ?? input.LevelId;
        if (await db.AcademicYears.FirstOrDefaultAsync(y => y.Id == (group == null ? yearId : group.AcademicYearId)) is not { } year ||
            !await db.Levels.AnyAsync(l => l.Id == levelId))
        {
            return ServiceResult<SubjectGroup>.NotFound();
        }

        if (year.IsClosed)
        {
            return ServiceResult<SubjectGroup>.Fail(ValidationMessages.YearClosed, year.Name);
        }

        var name = input.Name.Trim();
        var names = await db.SubjectGroups.Where(g => g.AcademicYearId == year.Id && g.LevelId == levelId && g.Id != id).Select(g => g.Name).ToListAsync();
        if (names.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<SubjectGroup>.Fail(ValidationMessages.AlreadyExists, name);
        }

        var chosen = input.Subjects.Where(s => s.Value != SubjectUse.No).ToDictionary(s => s.Key, s => s.Value == SubjectUse.Compulsory);
        if (chosen.Count == 0)
        {
            return ServiceResult<SubjectGroup>.Fail("Choose at least one subject.");
        }

        var known = await db.Subjects.Where(s => chosen.Keys.Contains(s.Id)).ToListAsync();
        if (known.Count != chosen.Count || known.Any(s => !s.IsActive && group?.Items.Any(i => i.SubjectId == s.Id) != true))
        {
            return ServiceResult<SubjectGroup>.Fail("Choose values from the lists.");
        }

        var optional = chosen.Count(c => !c.Value);
        if (input.ChooseMin > input.ChooseMax || input.ChooseMax > optional)
        {
            return ServiceResult<SubjectGroup>.Fail(
                "Check the limits: the minimum cannot be more than the maximum, and the maximum cannot be more than the {0} optional subjects.", optional);
        }

        if (group is null)
        {
            db.SubjectGroups.Add(group = new SubjectGroup { AcademicYearId = year.Id, LevelId = levelId!.Value, Name = name });
        }

        (group.Name, group.ChooseMin, group.ChooseMax) = (name, input.ChooseMin!.Value, input.ChooseMax!.Value);
        db.RemoveRange(group.Items.Where(i => !chosen.ContainsKey(i.SubjectId)).ToList());
        foreach (var (subjectId, isCompulsory) in chosen)
        {
            if (group.Items.FirstOrDefault(i => i.SubjectId == subjectId) is { } item)
            {
                item.IsCompulsory = isCompulsory;
            }
            else
            {
                group.Items.Add(new SubjectGroupItem { SubjectId = subjectId, IsCompulsory = isCompulsory });
            }
        }

        await db.SaveChangesAsync();
        return ServiceResult<SubjectGroup>.Ok(group);
    }

    public async Task<ServiceResult<SubjectGroup>> DeleteGroupAsync(Guid id)
    {
        if (await GetGroupAsync(id) is not { } group)
        {
            return ServiceResult<SubjectGroup>.NotFound();
        }

        if (group.AcademicYear!.IsClosed)
        {
            return ServiceResult<SubjectGroup>.Fail(ValidationMessages.YearClosed, group.AcademicYear.Name);
        }

        if (await db.Enrolments.AnyAsync(e => e.SubjectGroupId == id))
        {
            return ServiceResult<SubjectGroup>.Fail("{0} is in use, so it cannot be deleted.", group.Name);
        }

        db.RemoveRange(group.Items);
        db.Remove(group);
        await db.SaveChangesAsync();
        return ServiceResult<SubjectGroup>.Ok(group);
    }
}
