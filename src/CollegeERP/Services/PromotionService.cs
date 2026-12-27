using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class PromotionService(AppDbContext db, ICurrentUser user, ICurrentInstitution institution) : IPromotionService
{
    public async Task<IReadOnlyList<(Level Level, int Students)>> GetLevelsAsync(Guid yearId)
    {
        var counts = await Studying().Where(e => e.AcademicYearId == yearId).GroupBy(e => e.LevelId)
            .Select(g => new { LevelId = g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.LevelId, g => g.Count);
        return (await db.Levels.Include(l => l.Programme).Where(l => counts.Keys.Contains(l.Id))
                .OrderBy(l => l.Programme!.Name).ThenBy(l => l.Order).ThenBy(l => l.Name).ToListAsync())
            .Select(l => (l, counts[l.Id])).ToList();
    }

    public async Task<IReadOnlyList<PromotionBatchItem>> GetBatchesAsync(Guid fromYearId)
    {
        var batches = await db.PromotionBatches.Include(b => b.ToYear).Include(b => b.Level!.Programme).Include(b => b.Section)
            .Where(b => b.FromYearId == fromYearId).OrderByDescending(b => b.MadeUtc).ToListAsync();
        var counts = (await db.Enrolments.Where(e => e.AcademicYearId == fromYearId && e.OutcomeBatchId != null)
            .GroupBy(e => new { e.OutcomeBatchId, e.Outcome }).Select(g => new { g.Key.OutcomeBatchId, g.Key.Outcome, Count = g.Count() }).ToListAsync())
            .ToLookup(c => c.OutcomeBatchId, c => (c.Outcome, c.Count));
        var makers = batches.Select(b => b.MadeBy).Distinct().ToList();
        var names = await db.Users.Where(u => u.InstitutionId == institution.Id && makers.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName);
        return batches.Select(b => new PromotionBatchItem(b, names.GetValueOrDefault(b.MadeBy ?? ""), counts[b.Id].OrderBy(c => c.Outcome).ToList())).ToList();
    }

    public async Task<PromotionPlan?> GetPlanAsync(Guid fromYearId, Guid levelId, Guid? sectionId, Guid? toYearId)
    {
        var years = await db.AcademicYears.OrderBy(y => y.StartDate).ToListAsync();
        var section = sectionId is null ? null
            : await db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId && s.LevelId == levelId && s.AcademicYearId == fromYearId);
        if (years.FirstOrDefault(y => y.Id == fromYearId) is not { } from || (sectionId is not null && section is null) ||
            await db.Levels.Include(l => l.Programme).FirstOrDefaultAsync(l => l.Id == levelId) is not { } level)
        {
            return null;
        }

        var later = years.Where(y => y.StartDate > from.StartDate && !y.IsClosed).ToList();
        var to = toYearId is null ? later.FirstOrDefault() : later.FirstOrDefault(y => y.Id == toYearId);
        if (to is null && toYearId is not null)
        {
            return null;
        }

        var next = level.IsFinal ? null
            : await db.Levels.Where(l => l.ProgrammeId == level.ProgrammeId && l.IsActive && l.Order > level.Order).OrderBy(l => l.Order).ThenBy(l => l.Name).FirstOrDefaultAsync();
        var students = await Studying().Include(e => e.Student).Include(e => e.Section)
            .Where(e => e.AcademicYearId == fromYearId && e.LevelId == levelId && (sectionId == null || e.SectionId == sectionId)).ToListAsync();
        var enrolled = to is null ? []
            : (await db.Enrolments.Where(e => e.AcademicYearId == to.Id && e.ProgrammeId == level.ProgrammeId).Select(e => e.StudentId).ToListAsync()).ToHashSet();
        return new PromotionPlan(from, level, section, later, to, next,
            students.OrderBy(e => e.Section?.Name).ThenBy(e => e.RollNumber ?? int.MaxValue).ThenBy(e => e.Student!.FullName, StringComparer.CurrentCultureIgnoreCase)
                .Select(e => new PromotionStudent(e, enrolled.Contains(e.StudentId))).ToList(),
            to is null || next is null ? [] : await db.Sections.Where(s => s.AcademicYearId == to.Id && s.LevelId == next.Id).OrderBy(s => s.Name).ToListAsync());
    }

    public async Task<ServiceResult<PromotionBatch>> PromoteAsync(Guid fromYearId, Guid levelId, Guid? sectionId, PromotionInput input)
    {
        if (await GetPlanAsync(fromYearId, levelId, sectionId, input.ToYearId) is not { } plan)
        {
            return ServiceResult<PromotionBatch>.NotFound();
        }

        if (plan.From.IsClosed)
        {
            return ServiceResult<PromotionBatch>.Fail(ValidationMessages.YearClosed, plan.From.Name);
        }

        // The office confirms what it saw on the page, not what the class has become since.
        var students = plan.Students.Where(s => !s.IsEnrolled).Select(s => s.Enrolment).ToList();
        if (!students.Select(e => e.Id).ToHashSet().SetEquals(input.Outcomes.Keys) || plan.To?.Id != input.ToYearId)
        {
            return ServiceResult<PromotionBatch>.Fail(ValidationMessages.ClassChanged);
        }

        var chosen = new List<(Enrolment Enrolment, EnrolmentOutcome Outcome)>();
        foreach (var enrolment in students.Where(e => !string.IsNullOrEmpty(input.Outcomes[e.Id])))
        {
            if (!Enum.TryParse<EnrolmentOutcome>(input.Outcomes[enrolment.Id], out var outcome) || !plan.Choices.Contains(outcome))
            {
                return ServiceResult<PromotionBatch>.Fail("Choose values from the lists.");
            }

            chosen.Add((enrolment, outcome));
        }

        if (chosen.Count == 0)
        {
            return ServiceResult<PromotionBatch>.Fail("Choose an outcome for at least one student.");
        }

        var ending = chosen.Where(c => c.Outcome is EnrolmentOutcome.Completed or EnrolmentOutcome.Left).ToList();
        if (ending.Count > 0 && (input.LeavingDate is null || (string.IsNullOrWhiteSpace(input.LeavingReason) && ending.Any(c => c.Outcome == EnrolmentOutcome.Left))))
        {
            return ServiceResult<PromotionBatch>.Fail("Write the date for students who leave or complete, and the reason for those who leave.");
        }

        var batch = new PromotionBatch { FromYearId = plan.From.Id, ToYearId = plan.To?.Id, LevelId = levelId, SectionId = sectionId, MadeBy = user.Id };
        var (created, problem) = await PlaceAsync(plan, batch, chosen, input);
        if (problem is not null)
        {
            return problem;
        }

        db.PromotionBatches.Add(batch);
        db.Enrolments.AddRange(created);
        foreach (var (enrolment, outcome) in chosen)
        {
            (enrolment.Outcome, enrolment.OutcomeBatchId) = (outcome, batch.Id);
        }

        // A student with a second programme goes on with that one.
        var endingStudents = ending.Select(c => c.Enrolment.StudentId).ToList();
        var endingIds = ending.Select(c => c.Enrolment.Id).ToList();
        var staying = (await Studying().Where(e => endingStudents.Contains(e.StudentId) && !endingIds.Contains(e.Id) && e.AcademicYear!.StartDate >= plan.From.StartDate)
            .Select(e => e.StudentId).ToListAsync()).ToHashSet();
        foreach (var (enrolment, outcome) in ending.Where(c => !staying.Contains(c.Enrolment.StudentId)))
        {
            End(enrolment.Student!, outcome == EnrolmentOutcome.Left ? StudentStatus.Left : StudentStatus.Completed, input.LeavingDate!.Value, input.LeavingReason);
        }

        return await SaveAsync(batch, ValidationMessages.ClassChanged);
    }

    public async Task<ServiceResult<PromotionBatch>> UndoAsync(Guid batchId)
    {
        if (await db.PromotionBatches.Include(b => b.FromYear).Include(b => b.ToYear).FirstOrDefaultAsync(b => b.Id == batchId) is not { } batch)
        {
            return ServiceResult<PromotionBatch>.NotFound();
        }

        if (new[] { batch.FromYear, batch.ToYear }.FirstOrDefault(y => y?.IsClosed == true) is { } closed)
        {
            return ServiceResult<PromotionBatch>.Fail(ValidationMessages.YearClosed, closed.Name);
        }

        var created = await db.Enrolments.Include(e => e.Subjects).Where(e => e.CreatedBatchId == batchId).ToListAsync();
        if (created.Any(e => e.Outcome != EnrolmentOutcome.Studying))
        {
            return ServiceResult<PromotionBatch>.Fail(ValidationMessages.HasLaterRecords);
        }

        db.RemoveRange(created.SelectMany(e => e.Subjects).ToList());
        db.RemoveRange(created);
        await ReopenAsync(await db.Enrolments.Include(e => e.Student).Where(e => e.OutcomeBatchId == batchId).ToListAsync());
        db.PromotionBatches.Remove(batch);
        // Attendance, results and fees will refer to an enrolment, and then the database refuses to delete it.
        return await SaveAsync(batch, ValidationMessages.HasLaterRecords);
    }

    public async Task<ServiceResult<Student>> LeaveAsync(Guid studentId, LeavingInput input)
    {
        if (await db.Students.FirstOrDefaultAsync(s => s.Id == studentId && s.Status == StudentStatus.Submitted && s.EnrolmentNumber != null) is not { } student)
        {
            return ServiceResult<Student>.NotFound();
        }

        if (input.Status is not (StudentStatus.Left or StudentStatus.Completed))
        {
            return ServiceResult<Student>.Fail("Choose values from the lists.");
        }

        if (input.Status == StudentStatus.Left && string.IsNullOrWhiteSpace(input.Reason))
        {
            return ServiceResult<Student>.Fail("Write the reason for leaving.");
        }

        // The latest enrolment of each programme. An earlier one without an outcome is only history.
        var latest = (await db.Enrolments.Include(e => e.AcademicYear).Where(e => e.StudentId == studentId).ToListAsync())
            .GroupBy(e => e.ProgrammeId).Select(g => g.MaxBy(e => e.AcademicYear!.StartDate)!).Where(e => e.Outcome == EnrolmentOutcome.Studying).ToList();
        if (latest.FirstOrDefault(e => e.AdmissionDate > input.Date) is { } later)
        {
            return ServiceResult<Student>.Fail("The date cannot be before the admission date, {0}.", later.AdmissionDate.ToString("dd MMM yyyy"));
        }

        foreach (var enrolment in latest.Where(e => !e.AcademicYear!.IsClosed))
        {
            enrolment.Outcome = input.Status == StudentStatus.Left ? EnrolmentOutcome.Left : EnrolmentOutcome.Completed;
        }

        End(student, input.Status, input.Date!.Value, input.Reason);
        await db.SaveChangesAsync();
        return ServiceResult<Student>.Ok(student);
    }

    public async Task<ServiceResult<Student>> UndoLeavingAsync(Guid studentId)
    {
        if (await db.Students.FirstOrDefaultAsync(s => s.Id == studentId && (s.Status == StudentStatus.Left || s.Status == StudentStatus.Completed)) is not { } student)
        {
            return ServiceResult<Student>.NotFound();
        }

        var outcome = student.Status == StudentStatus.Left ? EnrolmentOutcome.Left : EnrolmentOutcome.Completed;
        var ended = (await db.Enrolments.Include(e => e.AcademicYear).Include(e => e.Student).Where(e => e.StudentId == studentId && e.Outcome == outcome).ToListAsync())
            .GroupBy(e => e.AcademicYear!).MaxBy(g => g.Key.StartDate);
        if (ended?.Key is { IsClosed: true } closed)
        {
            return ServiceResult<Student>.Fail(ValidationMessages.YearClosed, closed.Name);
        }

        await ReopenAsync(ended?.ToList() ?? []);
        Reinstate(student);
        await db.SaveChangesAsync();
        return ServiceResult<Student>.Ok(student);
    }

    private IQueryable<Enrolment> Studying() => db.Enrolments.Where(e => e.Outcome == EnrolmentOutcome.Studying && e.Student!.Status == StudentStatus.Submitted);

    // The new enrolments, without a roll number or subjects: those belong to the new class.
    private async Task<(List<Enrolment> Created, ServiceResult<PromotionBatch>? Problem)> PlaceAsync(
        PromotionPlan plan, PromotionBatch batch, List<(Enrolment Enrolment, EnrolmentOutcome Outcome)> chosen, PromotionInput input)
    {
        if (plan.To is not { } to)
        {
            return ([], null);
        }

        var sameLevel = await db.Sections.Where(s => s.AcademicYearId == to.Id && s.LevelId == plan.Level.Id).ToListAsync();
        var created = new List<Enrolment>();
        foreach (var (old, outcome) in chosen.Where(c => c.Outcome is not (EnrolmentOutcome.Completed or EnrolmentOutcome.Left)))
        {
            var repeats = outcome == EnrolmentOutcome.Repeating;
            var wanted = input.Sections.GetValueOrDefault(old.SectionId?.ToString() ?? PromotionInput.NoSection);
            var section = repeats
                ? sameLevel.FirstOrDefault(s => string.Equals(s.Name, old.Section?.Name, StringComparison.OrdinalIgnoreCase))
                : plan.NewSections.FirstOrDefault(s => s.Id == wanted);
            if (!repeats && wanted is not null && section is null)
            {
                return ([], ServiceResult<PromotionBatch>.Fail("Choose values from the lists."));
            }

            created.Add(new Enrolment
            {
                StudentId = old.StudentId, AcademicYearId = to.Id, ProgrammeId = plan.Level.ProgrammeId, LevelId = repeats ? plan.Level.Id : plan.Next!.Id,
                SectionId = section?.Id, AdmissionDate = to.StartDate, UniversityNumber = old.UniversityNumber, CreatedBatchId = batch.Id
            });
        }

        if (!input.ConfirmFull)
        {
            foreach (var group in created.Where(e => e.SectionId is not null).GroupBy(e => e.SectionId))
            {
                var section = sameLevel.Concat(plan.NewSections).First(s => s.Id == group.Key);
                var count = group.Count() + await db.Enrolments.CountAsync(e =>
                    e.SectionId == section.Id && e.Outcome != EnrolmentOutcome.Left && e.Student!.Status != StudentStatus.Cancelled);
                if (count > section.Capacity)
                {
                    var level = section.LevelId == plan.Level.Id ? plan.Level : plan.Next!;
                    return ([], ServiceResult<PromotionBatch>.Fail(ValidationMessages.SectionWouldBeFull, $"{level.Name} {section.Name}", count, section.Capacity!));
                }
            }
        }

        return (created, null);
    }

    // Everything of one step is in one save, which the database does completely or not at all.
    private async Task<ServiceResult<PromotionBatch>> SaveAsync(PromotionBatch batch, string problem)
    {
        try
        {
            await db.SaveChangesAsync();
            return ServiceResult<PromotionBatch>.Ok(batch);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult<PromotionBatch>.Fail(problem);
        }
    }

    // Takes back the outcome. Somebody else may have the roll number of a student who had left.
    private async Task ReopenAsync(List<Enrolment> enrolments)
    {
        var places = enrolments.Where(e => e.Outcome == EnrolmentOutcome.Left && e.RollNumber != null).Select(e => e.LevelId).Distinct().ToList();
        var years = enrolments.Select(e => e.AcademicYearId).Distinct().ToList();
        var used = (await db.Enrolments.Where(e => places.Contains(e.LevelId) && years.Contains(e.AcademicYearId) && e.Outcome != EnrolmentOutcome.Left && e.RollNumber != null)
            .Select(e => new { e.AcademicYearId, e.LevelId, e.SectionId, e.RollNumber }).ToListAsync()).ToHashSet();
        foreach (var enrolment in enrolments)
        {
            if (enrolment.Outcome == EnrolmentOutcome.Left && enrolment.RollNumber is not null &&
                !used.Add(new { enrolment.AcademicYearId, enrolment.LevelId, enrolment.SectionId, enrolment.RollNumber }))
            {
                enrolment.RollNumber = null;
            }

            // The status may come from another programme that ended later.
            if ((enrolment.Outcome, enrolment.Student!.Status) is (EnrolmentOutcome.Left, StudentStatus.Left) or (EnrolmentOutcome.Completed, StudentStatus.Completed))
            {
                Reinstate(enrolment.Student);
            }

            (enrolment.Outcome, enrolment.OutcomeBatchId) = (EnrolmentOutcome.Studying, null);
        }
    }

    private static void End(Student student, StudentStatus status, DateOnly date, string? reason) =>
        (student.Status, student.LeavingDate, student.LeavingReason) = (status, date, status == StudentStatus.Left ? reason!.Trim() : null);

    private static void Reinstate(Student student) =>
        (student.Status, student.LeavingDate, student.LeavingReason) = (StudentStatus.Submitted, null, null);
}
