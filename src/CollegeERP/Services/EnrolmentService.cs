using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class EnrolmentService(AppDbContext db, INumberSeriesService numbers) : IEnrolmentService
{
    public async Task<IReadOnlyList<Enrolment>> GetHistoryAsync(Guid studentId) =>
        await WithDetails().AsNoTracking().Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.AcademicYear!.StartDate).ThenBy(e => e.Level!.Programme!.Name).ToListAsync();

    public Task<Enrolment?> GetAsync(Guid id) => WithDetails().Include(e => e.Student).FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<ClassItem>> GetClassesAsync(Guid yearId, bool everyPlace = false)
    {
        var levels = await db.Levels.AsNoTracking().Include(l => l.Programme)
            .OrderBy(l => l.Programme!.Name).ThenBy(l => l.Order).ThenBy(l => l.Name).ToListAsync();
        var sections = (await db.Sections.AsNoTracking().Where(s => s.AcademicYearId == yearId).OrderBy(s => s.Name).ToListAsync()).ToLookup(s => s.LevelId);
        var counts = await Present().Where(e => e.AcademicYearId == yearId)
            .GroupBy(e => new { e.LevelId, e.SectionId }).Select(g => new { g.Key.LevelId, g.Key.SectionId, Count = g.Count() }).ToListAsync();
        int Count(Guid level, Guid? section) => counts.FirstOrDefault(c => c.LevelId == level && c.SectionId == section)?.Count ?? 0;

        var classes = new List<ClassItem>();
        foreach (var level in levels)
        {
            var isOpen = level.IsActive && level.Programme!.IsActive;
            var unplaced = Count(level.Id, null);
            if (unplaced > 0 || (isOpen && (everyPlace || !sections[level.Id].Any())))
            {
                classes.Add(new ClassItem(new ClassPlace(level.Id, null), level.Programme!.Name, level.Name, null, null, unplaced));
            }

            classes.AddRange(sections[level.Id]
                .Select(s => new ClassItem(new ClassPlace(level.Id, s.Id), level.Programme!.Name, level.Name, s.Name, s.Capacity, Count(level.Id, s.Id)))
                .Where(c => isOpen || c.Students > 0));
        }

        return classes;
    }

    public async Task<IReadOnlyList<Enrolment>> GetStudentsAsync(Guid yearId, ClassPlace place) =>
        (await WithDetails().Include(e => e.Student)
            .Where(e => e.AcademicYearId == yearId && e.LevelId == place.LevelId && e.SectionId == place.SectionId && e.Student!.Status != StudentStatus.Cancelled)
            .ToListAsync())
        .OrderBy(e => e.Outcome == EnrolmentOutcome.Left).ThenBy(e => e.RollNumber ?? int.MaxValue).ThenBy(e => e.Student!.FullName, StringComparer.CurrentCultureIgnoreCase).ToList();

    public async Task<ServiceResult<Enrolment>> EnrolAsync(Guid studentId, Guid yearId, EnrolmentInput input)
    {
        if (await db.Students.FirstOrDefaultAsync(s => s.Id == studentId) is not { Status: StudentStatus.Draft or StudentStatus.Submitted } student ||
            await db.AcademicYears.FirstOrDefaultAsync(y => y.Id == yearId) is not { } year)
        {
            return ServiceResult<Enrolment>.NotFound();
        }

        if (student.Status == StudentStatus.Draft)
        {
            return ServiceResult<Enrolment>.Fail("Submit the admission first. A draft cannot be enrolled.");
        }

        var enrolment = new Enrolment { StudentId = studentId, AcademicYearId = yearId };
        var (level, problem) = await PlaceAsync(enrolment, year, input);
        if (problem is not null)
        {
            return problem;
        }

        db.Enrolments.Add(enrolment);
        try
        {
            if (student.EnrolmentNumber is null)
            {
                await numbers.SaveWithNumberAsync(NumberPurpose.EnrolmentNumber, year, level!,
                    number => db.Students.AnyAsync(s => s.EnrolmentNumber == number), number => student.EnrolmentNumber = number);
            }
            else
            {
                await db.SaveChangesAsync();
            }
        }
        catch (DbUpdateException)
        {
            // Two people enrolled the same student at the same moment.
            db.ChangeTracker.Clear();
            if (await FindProblemAsync(enrolment, level!, year) is { } clash)
            {
                return clash;
            }

            throw;
        }

        return ServiceResult<Enrolment>.Ok(enrolment);
    }

    public async Task<ServiceResult<Enrolment>> UpdateAsync(Guid id, EnrolmentInput input)
    {
        if (await FindOpenAsync(id) is not { } enrolment)
        {
            return ServiceResult<Enrolment>.NotFound();
        }

        var (levelId, sectionId, roll) = (enrolment.LevelId, enrolment.SectionId, enrolment.RollNumber);
        var place = ClassPlace.Read(input.Place);
        if (place is not null && place != new ClassPlace(levelId, sectionId) && input.RollNumber == roll)
        {
            // The old number belongs to the old class.
            input.RollNumber = null;
        }

        var (_, problem) = await PlaceAsync(enrolment, enrolment.AcademicYear!, input);
        if (problem is not null)
        {
            db.ChangeTracker.Clear();
            return problem;
        }

        if (enrolment.LevelId != levelId)
        {
            // Subject groups belong to a level.
            enrolment.SubjectGroupId = null;
            db.RemoveRange(enrolment.Subjects.ToList());
        }

        await db.SaveChangesAsync();
        return ServiceResult<Enrolment>.Ok(enrolment);
    }

    public async Task<ServiceResult<object>> SetRollNumbersAsync(Guid yearId, ClassPlace place, IReadOnlyDictionary<Guid, int?> numbers)
    {
        var (enrolments, problem) = await FindClassAsync(yearId, place);
        if (problem is not null)
        {
            return problem;
        }

        var wanted = enrolments.ToDictionary(e => e, e => numbers.TryGetValue(e.Id, out var number) ? number : e.RollNumber);
        if (wanted.Values.FirstOrDefault(n => n is < 1 or > 99999) is { } wrong)
        {
            return ServiceResult<object>.Fail("{0} is not a possible roll number. Use 1 to 99999.", wrong);
        }

        return wanted.Values.Where(n => n is not null).GroupBy(n => n).FirstOrDefault(g => g.Count() > 1)?.Key is { } twice
            ? ServiceResult<object>.Fail(ValidationMessages.RollNumberTaken, twice)
            : await SaveRollNumbersAsync(wanted);
    }

    public async Task<ServiceResult<object>> AssignRollNumbersAsync(Guid yearId, ClassPlace place, RollOrder order)
    {
        var (enrolments, problem) = await FindClassAsync(yearId, place);
        if (problem is not null)
        {
            return problem;
        }

        var byName = enrolments.OrderBy(e => e.Student!.FullName, StringComparer.CurrentCultureIgnoreCase).ToList();
        var sorted = order switch
        {
            RollOrder.AdmissionDate => byName.OrderBy(e => e.AdmissionDate).ThenBy(e => e.Student!.CreatedUtc),
            // A longer number is a later one: 10000 comes after 9999.
            RollOrder.EnrolmentNumber => byName.OrderBy(e => e.Student!.EnrolmentNumber!.Length).ThenBy(e => e.Student!.EnrolmentNumber, StringComparer.Ordinal),
            _ => byName.AsEnumerable()
        };
        return await SaveRollNumbersAsync(sorted.Select((e, i) => (e, i)).ToDictionary(x => x.e, x => (int?)x.i + 1));
    }

    public async Task<ServiceResult<SubjectGroup>> ApplyGroupAsync(Guid yearId, ClassPlace place, Guid groupId)
    {
        var (enrolments, problem) = await FindClassAsync(yearId, place);
        if (problem is not null)
        {
            return problem.IsNotFound ? ServiceResult<SubjectGroup>.NotFound() : ServiceResult<SubjectGroup>.Fail(problem.Error!, problem.ErrorValues);
        }

        if (await FindGroupAsync(yearId, place.LevelId, groupId) is not { } group)
        {
            return ServiceResult<SubjectGroup>.NotFound();
        }

        foreach (var enrolment in enrolments)
        {
            Allocate(enrolment, group, enrolment.Subjects.Select(s => s.SubjectId).ToList());
        }

        await db.SaveChangesAsync();
        return ServiceResult<SubjectGroup>.Ok(group);
    }

    public async Task<ServiceResult<Enrolment>> SetSubjectsAsync(Guid id, Guid groupId, IReadOnlyCollection<Guid> optional)
    {
        if (await FindOpenAsync(id) is not { } enrolment ||
            await FindGroupAsync(enrolment.AcademicYearId, enrolment.LevelId, groupId) is not { } group)
        {
            return ServiceResult<Enrolment>.NotFound();
        }

        if (enrolment.AcademicYear!.IsClosed)
        {
            return ServiceResult<Enrolment>.Fail(ValidationMessages.YearClosed, enrolment.AcademicYear.Name);
        }

        var chosen = optional.Distinct().ToList();
        if (chosen.Any(c => !group.Items.Any(i => i.SubjectId == c && !i.IsCompulsory)))
        {
            return ServiceResult<Enrolment>.Fail("Choose values from the lists.");
        }

        if (chosen.Count < group.ChooseMin || chosen.Count > group.ChooseMax)
        {
            return group.ChooseMin == group.ChooseMax
                ? ServiceResult<Enrolment>.Fail("{0}: choose exactly {1} optional subjects. You chose {2}.", group.Name, group.ChooseMin, chosen.Count)
                : ServiceResult<Enrolment>.Fail("{0}: choose {1} to {2} optional subjects. You chose {3}.", group.Name, group.ChooseMin, group.ChooseMax, chosen.Count);
        }

        Allocate(enrolment, group, chosen);
        await db.SaveChangesAsync();
        return ServiceResult<Enrolment>.Ok(enrolment);
    }

    private IQueryable<Enrolment> WithDetails() => db.Enrolments
        .Include(e => e.AcademicYear).Include(e => e.Level!.Programme).Include(e => e.Section).Include(e => e.SubjectGroup)
        .Include(e => e.Subjects).ThenInclude(s => s.Subject);

    private async Task<Enrolment?> FindOpenAsync(Guid id) => await GetAsync(id) is { Student.Status: StudentStatus.Submitted, Outcome: EnrolmentOutcome.Studying } enrolment ? enrolment : null;

    // Everyone who sits in the class, also after the year has ended. Not those who left it.
    private IQueryable<Enrolment> Present() => db.Enrolments.Where(e => e.Outcome != EnrolmentOutcome.Left && e.Student!.Status != StudentStatus.Cancelled);

    private Task<SubjectGroup?> FindGroupAsync(Guid yearId, Guid levelId, Guid groupId) =>
        db.SubjectGroups.Include(g => g.Items).FirstOrDefaultAsync(g => g.Id == groupId && g.AcademicYearId == yearId && g.LevelId == levelId);

    private async Task<(IReadOnlyList<Enrolment> Enrolments, ServiceResult<object>? Problem)> FindClassAsync(Guid yearId, ClassPlace place)
    {
        if (await db.AcademicYears.FirstOrDefaultAsync(y => y.Id == yearId) is not { } year)
        {
            return ([], ServiceResult<object>.NotFound());
        }

        return year.IsClosed
            ? ([], ServiceResult<object>.Fail(ValidationMessages.YearClosed, year.Name))
            : ((await GetStudentsAsync(yearId, place)).Where(e => e.Outcome != EnrolmentOutcome.Left).ToList(), null);
    }

    // Puts the input into the enrolment. On a problem the caller must not save it.
    private async Task<(Level? Level, ServiceResult<Enrolment>? Problem)> PlaceAsync(Enrolment enrolment, AcademicYear year, EnrolmentInput input)
    {
        if (year.IsClosed)
        {
            return (null, ServiceResult<Enrolment>.Fail(ValidationMessages.YearClosed, year.Name));
        }

        var place = ClassPlace.Read(input.Place);
        var level = place is null ? null : await db.Levels.Include(l => l.Programme).FirstOrDefaultAsync(l => l.Id == place.LevelId);
        var section = place?.SectionId is not { } sectionId ? null
            : await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.AcademicYearId == year.Id && s.LevelId == place.LevelId);
        var isNew = db.Entry(enrolment).State == EntityState.Detached;
        if (level is null || (section is null && place!.SectionId is not null) ||
            ((isNew || enrolment.LevelId != level.Id) && !(level.IsActive && level.Programme!.IsActive)))
        {
            return (null, ServiceResult<Enrolment>.Fail("Choose values from the lists."));
        }

        if (section?.Capacity is { } capacity && !input.ConfirmFull && (isNew || enrolment.SectionId != section.Id))
        {
            var count = await Present().CountAsync(e => e.SectionId == section.Id);
            if (count >= capacity)
            {
                return (null, ServiceResult<Enrolment>.Fail(ValidationMessages.SectionFull, $"{level.Name} {section.Name}", count, capacity));
            }
        }

        (enrolment.ProgrammeId, enrolment.LevelId, enrolment.SectionId) = (level.ProgrammeId, level.Id, section?.Id);
        (enrolment.RollNumber, enrolment.AdmissionDate) = (input.RollNumber, input.AdmissionDate!.Value);
        (enrolment.FormNumber, enrolment.UniversityNumber) = (Clean(input.FormNumber), Clean(input.UniversityNumber));
        return (level, await FindProblemAsync(enrolment, level, year));
    }

    // What the database would refuse, in words.
    private async Task<ServiceResult<Enrolment>?> FindProblemAsync(Enrolment enrolment, Level level, AcademicYear year)
    {
        var others = db.Enrolments.Where(e => e.Id != enrolment.Id && e.AcademicYearId == year.Id);
        if (await others.AnyAsync(e => e.StudentId == enrolment.StudentId && e.ProgrammeId == level.ProgrammeId))
        {
            return ServiceResult<Enrolment>.Fail("This student is already enrolled in {0} for {1}.", level.Programme!.Name, year.Name);
        }

        return enrolment.RollNumber is { } roll &&
            await others.AnyAsync(e => e.LevelId == enrolment.LevelId && e.SectionId == enrolment.SectionId && e.RollNumber == roll && e.Outcome != EnrolmentOutcome.Left)
            ? ServiceResult<Enrolment>.Fail(ValidationMessages.RollNumberTaken, roll)
            : null;
    }

    private async Task<ServiceResult<object>> SaveRollNumbersAsync(IReadOnlyDictionary<Enrolment, int?> wanted)
    {
        var changed = wanted.Where(w => w.Key.RollNumber != w.Value).ToList();
        // First free the old numbers: two students may be swapping theirs, and the database never allows a number twice.
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var (enrolment, _) in changed)
        {
            enrolment.RollNumber = null;
        }

        await db.SaveChangesAsync();
        foreach (var (enrolment, number) in changed)
        {
            enrolment.RollNumber = number;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult<object>.Ok(changed);
    }

    private void Allocate(Enrolment enrolment, SubjectGroup group, IReadOnlyCollection<Guid> optional)
    {
        var wanted = group.Items.Where(i => i.IsCompulsory || optional.Contains(i.SubjectId)).ToList();
        enrolment.SubjectGroupId = group.Id;
        db.RemoveRange(enrolment.Subjects.Where(s => wanted.All(w => w.SubjectId != s.SubjectId)).ToList());
        foreach (var item in wanted)
        {
            if (enrolment.Subjects.FirstOrDefault(s => s.SubjectId == item.SubjectId) is { } subject)
            {
                subject.IsOptional = !item.IsCompulsory;
            }
            else
            {
                enrolment.Subjects.Add(new EnrolmentSubject { StudentId = enrolment.StudentId, SubjectId = item.SubjectId, IsOptional = !item.IsCompulsory });
            }
        }
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
