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
