using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class AcademicYearService(AppDbContext db, IHttpContextAccessor accessor) : IAcademicYearService
{
    public const string ViewedYearCookie = "CollegeERP.Year";

    public async Task<IReadOnlyList<AcademicYear>> GetAllAsync() =>
        await db.AcademicYears.OrderByDescending(y => y.StartDate).ToListAsync();

    public Task<AcademicYear?> GetAsync(Guid id) => db.AcademicYears.FirstOrDefaultAsync(y => y.Id == id);

    public async Task<IReadOnlyList<Term>> GetTermsAsync(Guid yearId) =>
        await db.Terms.Include(t => t.TermPattern).Where(t => t.AcademicYearId == yearId)
            .OrderBy(t => t.TermPattern!.Name).ThenBy(t => t.Order).ToListAsync();

    public async Task<YearSwitcher> GetSwitcherAsync()
    {
        var years = await GetAllAsync();
        // The cookie only picks one of the institution's own years.
        var chosen = accessor.HttpContext?.Request.Cookies[ViewedYearCookie];
        return new YearSwitcher(years,
            years.FirstOrDefault(y => y.Id.ToString() == chosen) ?? years.FirstOrDefault(y => y.IsCurrent) ?? years.FirstOrDefault());
    }

    public async Task<ServiceResult<AcademicYear>> CreateAsync(YearInput input)
    {
        var year = new AcademicYear
        {
            Name = input.Name.Trim(), StartDate = input.StartDate!.Value, EndDate = input.EndDate!.Value,
            IsCurrent = !await db.AcademicYears.AnyAsync(y => y.IsCurrent)
        };
        if (await CheckAsync(year) is { } problem)
        {
            return problem;
        }

        db.AcademicYears.Add(year);
        foreach (var pattern in await db.TermPatterns.ToListAsync())
        {
            db.Terms.AddRange(CreateTerms(year, pattern));
        }

        await db.SaveChangesAsync();
        return ServiceResult<AcademicYear>.Ok(year);
    }

    public Task<ServiceResult<AcademicYear>> UpdateAsync(Guid id, YearInput input) => ChangeOpenAsync(id, async year =>
    {
        var changed = new AcademicYear
        {
            Id = id, Name = input.Name.Trim(), StartDate = input.StartDate!.Value, EndDate = input.EndDate!.Value
        };
        if (await CheckAsync(changed) is { } problem)
        {
            return problem;
        }

        if (await db.Terms.AnyAsync(t => t.AcademicYearId == id && (t.StartDate < changed.StartDate || t.EndDate > changed.EndDate)))
        {
            return ServiceResult<AcademicYear>.Fail("Some terms are outside these dates. Change the dates of the terms first.");
        }

        if (await db.CalendarDays.AnyAsync(d => d.AcademicYearId == id && (d.Date < changed.StartDate || d.Date > changed.EndDate)))
        {
            return ServiceResult<AcademicYear>.Fail("Some holidays are outside these dates. Delete them first.");
        }

        (year.Name, year.StartDate, year.EndDate) = (changed.Name, changed.StartDate, changed.EndDate);
        return null;
    });

    public Task<ServiceResult<AcademicYear>> UpdateTermsAsync(Guid yearId, IReadOnlyList<TermInput> inputs) => ChangeOpenAsync(yearId, async year =>
    {
        var terms = await GetTermsAsync(yearId);
        foreach (var input in inputs)
        {
            if (terms.FirstOrDefault(t => t.Id == input.Id) is { } term)
            {
                (term.Name, term.StartDate, term.EndDate) = (input.Name.Trim(), input.StartDate!.Value, input.EndDate!.Value);
            }
        }

        if (terms.FirstOrDefault(t => t.EndDate < t.StartDate || t.StartDate < year.StartDate || t.EndDate > year.EndDate) is { } outside)
        {
            return ServiceResult<AcademicYear>.Fail("{0} must end after it starts and stay inside the academic year.", outside.Name);
        }

        var clash = terms.GroupBy(t => t.TermPatternId).SelectMany(g => g.Zip(g.Skip(1))).FirstOrDefault(p => p.Second.StartDate <= p.First.EndDate);
        return clash.First is null ? null : ServiceResult<AcademicYear>.Fail("{0} and {1} overlap.", clash.First.Name, clash.Second.Name);
    });

    public Task<ServiceResult<AcademicYear>> MakeCurrentAsync(Guid id) => ChangeOpenAsync(id, async year =>
    {
        foreach (var other in await db.AcademicYears.Where(y => y.IsCurrent).ToListAsync())
        {
            other.IsCurrent = false;
        }

        year.IsCurrent = true;
        return null;
    });

    public Task<ServiceResult<AcademicYear>> CloseAsync(Guid id) => ChangeOpenAsync(id, year =>
    {
        year.IsClosed = true;
        year.ReopenReason = null;
        return Task.FromResult<ServiceResult<AcademicYear>?>(null);
    });

    public async Task<ServiceResult<AcademicYear>> ReopenAsync(Guid id, string reason)
    {
        if (await GetAsync(id) is not { } year)
        {
            return ServiceResult<AcademicYear>.NotFound();
        }

        year.IsClosed = false;
        year.ReopenReason = reason.Trim();
        await db.SaveChangesAsync();
        return ServiceResult<AcademicYear>.Ok(year);
    }

    public async Task<ServiceResult<YearCopy>> CopyFromAsync(Guid id, Guid fromId)
    {
        if (await GetAsync(id) is not { } year || id == fromId || await GetAsync(fromId) is not { } from)
        {
            return ServiceResult<YearCopy>.NotFound();
        }

        if (year.IsClosed)
        {
            return ServiceResult<YearCopy>.Fail(ClosedMessage, year.Name);
        }

        // Case does not matter, as when somebody types the name.
        static (Guid, string) Key(Guid levelId, string name) => (levelId, name.ToUpperInvariant());
        var hasSections = (await db.Sections.Where(s => s.AcademicYearId == id).ToListAsync()).Select(s => Key(s.LevelId, s.Name)).ToHashSet();
        var sections = (await db.Sections.Where(s => s.AcademicYearId == fromId && s.Level!.IsActive && s.Level.Programme!.IsActive).ToListAsync())
            .Where(s => !hasSections.Contains(Key(s.LevelId, s.Name)))
            .Select(s => new Section { AcademicYearId = id, LevelId = s.LevelId, Name = s.Name, Capacity = s.Capacity }).ToList();

        var hasGroups = (await db.SubjectGroups.Where(g => g.AcademicYearId == id).ToListAsync()).Select(g => Key(g.LevelId, g.Name)).ToHashSet();
        var groups = new List<SubjectGroup>();
        foreach (var old in (await db.SubjectGroups.Include(g => g.Items).ThenInclude(i => i.Subject)
            .Where(g => g.AcademicYearId == fromId && g.Level!.IsActive && g.Level.Programme!.IsActive).ToListAsync())
            .Where(g => !hasGroups.Contains(Key(g.LevelId, g.Name))))
        {
            // Subjects that are no longer taught stay behind, so fewer optional ones may be left to choose from.
            var items = old.Items.Where(i => i.Subject!.IsActive).ToList();
            if (items.Count == 0)
            {
                continue;
            }

            var optional = items.Count(i => !i.IsCompulsory);
            var group = new SubjectGroup
            {
                AcademicYearId = id, LevelId = old.LevelId, Name = old.Name,
                ChooseMin = Math.Min(old.ChooseMin, optional), ChooseMax = Math.Min(old.ChooseMax, optional)
            };
            group.Items.AddRange(items.Select(i => new SubjectGroupItem { SubjectId = i.SubjectId, IsCompulsory = i.IsCompulsory }));
            groups.Add(group);
        }

        db.AddRange(sections);
        db.AddRange(groups);
        await db.SaveChangesAsync();
        return ServiceResult<YearCopy>.Ok(new YearCopy(from, sections.Count, groups.Count));
    }

    public async Task<IReadOnlyList<CalendarDay>> GetCalendarAsync(Guid yearId) =>
        await db.CalendarDays.Where(d => d.AcademicYearId == yearId).OrderBy(d => d.Date).ToListAsync();

    public Task<ServiceResult<AcademicYear>> SetWorkingDaysAsync(Guid yearId, IReadOnlyCollection<DayOfWeek> days) => ChangeOpenAsync(yearId, year =>
    {
        if (days.Count == 0 || !days.All(Enum.IsDefined))
        {
            return Task.FromResult<ServiceResult<AcademicYear>?>(ServiceResult<AcademicYear>.Fail("Choose at least one working day."));
        }

        year.WorkingDays = string.Concat(days.Distinct().Order().Select(d => (int)d));
        return Task.FromResult<ServiceResult<AcademicYear>?>(null);
    });

    public Task<ServiceResult<AcademicYear>> AddCalendarDaysAsync(Guid yearId, CalendarDayInput input) => ChangeOpenAsync(yearId, async year =>
    {
        var (first, last) = (input.Date!.Value, input.LastDate ?? input.Date.Value);
        if (first < year.StartDate || last > year.EndDate)
        {
            return ServiceResult<AcademicYear>.Fail("The dates must be inside the academic year {0}.", year.Name);
        }

        if (await db.CalendarDays.Where(d => d.AcademicYearId == yearId && d.Date >= first && d.Date <= last).OrderBy(d => d.Date).FirstOrDefaultAsync() is { } same)
        {
            return ServiceResult<AcademicYear>.Fail("{0} is already in the list: {1}. Delete it first.", same.Date.ToString("dd MMM yyyy"), same.Description);
        }

        for (var date = first; date <= last; date = date.AddDays(1))
        {
            db.CalendarDays.Add(new CalendarDay { AcademicYearId = yearId, Date = date, DayKind = input.DayKind, Description = input.Description.Trim() });
        }

        return null;
    });

    public Task<ServiceResult<AcademicYear>> DeleteCalendarDayAsync(Guid yearId, Guid dayId) => ChangeOpenAsync(yearId, async _ =>
    {
        if (await db.CalendarDays.FirstOrDefaultAsync(d => d.Id == dayId && d.AcademicYearId == yearId) is not { } day)
        {
            return ServiceResult<AcademicYear>.NotFound();
        }

        db.Remove(day);
        return null;
    });

    public async Task<DayStatus?> GetDayAsync(DateOnly date)
    {
        if (await db.AcademicYears.FirstOrDefaultAsync(y => y.StartDate <= date && y.EndDate >= date) is not { } year)
        {
            return null;
        }

        return await db.CalendarDays.FirstOrDefaultAsync(d => d.AcademicYearId == year.Id && d.Date == date) is { } day
            ? new DayStatus(day.DayKind == CalendarDayKind.WorkingDay, day.Description)
            : new DayStatus(year.WorksOn(date.DayOfWeek), null);
    }

    // Divides the year into equal parts. The dates can be changed afterwards.
    public static IEnumerable<Term> CreateTerms(AcademicYear year, TermPattern pattern)
    {
        var days = year.EndDate.DayNumber - year.StartDate.DayNumber + 1;
        for (var i = 0; i < pattern.TermCount; i++)
        {
            yield return new Term
            {
                AcademicYearId = year.Id, TermPatternId = pattern.Id, Order = i + 1,
                Name = pattern.TermCount == 1 ? pattern.Name : $"{pattern.Name} {i + 1}",
                StartDate = year.StartDate.AddDays(days * i / pattern.TermCount),
                EndDate = year.StartDate.AddDays(days * (i + 1) / pattern.TermCount - 1)
            };
        }
    }

    private async Task<ServiceResult<AcademicYear>?> CheckAsync(AcademicYear year)
    {
        if (year.EndDate <= year.StartDate)
        {
            return ServiceResult<AcademicYear>.Fail("The end date must be after the start date.");
        }

        if (year.EndDate.DayNumber - year.StartDate.DayNumber > 730)
        {
            return ServiceResult<AcademicYear>.Fail("An academic year cannot be longer than two years. Check the dates.");
        }

        var others = await db.AcademicYears.AsNoTracking().Where(y => y.Id != year.Id).ToListAsync();
        if (others.FirstOrDefault(y => string.Equals(y.Name, year.Name, StringComparison.OrdinalIgnoreCase)) is { } same)
        {
            return ServiceResult<AcademicYear>.Fail("{0} already exists.", same.Name);
        }

        return others.FirstOrDefault(y => y.StartDate <= year.EndDate && year.StartDate <= y.EndDate) is { } overlap
            ? ServiceResult<AcademicYear>.Fail("These dates overlap {0}, from {1} to {2}.", overlap.Name, overlap.StartDate.ToString("dd MMM yyyy"), overlap.EndDate.ToString("dd MMM yyyy"))
            : null;
    }

    private async Task<ServiceResult<AcademicYear>> ChangeOpenAsync(Guid id, Func<AcademicYear, Task<ServiceResult<AcademicYear>?>> change)
    {
        if (await GetAsync(id) is not { } year)
        {
            return ServiceResult<AcademicYear>.NotFound();
        }

        if (year.IsClosed)
        {
            return ServiceResult<AcademicYear>.Fail(ClosedMessage, year.Name);
        }

        if (await change(year) is { } problem)
        {
            // The half-made change must not be saved by anything else in this request.
            db.ChangeTracker.Clear();
            return problem;
        }

        await db.SaveChangesAsync();
        return ServiceResult<AcademicYear>.Ok(year);
    }

    public const string ClosedMessage = ValidationMessages.YearClosed;
}
