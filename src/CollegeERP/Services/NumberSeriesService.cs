using System.Globalization;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class NumberSeriesService(AppDbContext db, TimeProvider clock) : INumberSeriesService
{
    private const int MaxAttempts = 200;

    public async Task<NumberSeries> GetAsync(NumberPurpose purpose) =>
        await db.NumberSeries.FirstOrDefaultAsync(s => s.Purpose == purpose) ??
        new NumberSeries { Purpose = purpose, Pattern = NumberFormat.Year + NumberFormat.Number, Digits = 4 };

    public async Task<ServiceResult<NumberSeries>> SetAsync(NumberPurpose purpose, NumberFormatInput input)
    {
        if (NumberFormat.FindProblem(input.Pattern.Trim(), input.ResetRule) is { } problem)
        {
            return problem;
        }

        var series = await db.NumberSeries.FirstOrDefaultAsync(s => s.Purpose == purpose);
        if (series is null)
        {
            db.NumberSeries.Add(series = new NumberSeries { Purpose = purpose, Pattern = "" });
        }

        Apply(series, input);
        await db.SaveChangesAsync();
        return ServiceResult<NumberSeries>.Ok(series);
    }

    public async Task<ServiceResult<string>> GetSampleAsync(NumberPurpose purpose, NumberFormatInput input)
    {
        if (NumberFormat.FindProblem(input.Pattern.Trim(), input.ResetRule) is { } problem)
        {
            return ServiceResult<string>.Fail(problem.Error!, problem.ErrorValues);
        }

        var series = new NumberSeries { Purpose = purpose, Pattern = "" };
        Apply(series, input);
        var year = await db.AcademicYears.FirstOrDefaultAsync(y => y.IsCurrent);
        var level = await db.Levels.Include(l => l.Programme).Where(l => l.IsActive && l.Programme!.IsActive)
            .OrderBy(l => l.Programme!.Name).ThenBy(l => l.Order).FirstOrDefaultAsync();
        var (period, periodYear) = PeriodOf(series.ResetRule, year?.StartDate ?? Today());
        var last = await db.NumberCounters.Where(c => c.Purpose == purpose && c.Period == period).Select(c => c.LastNumber).FirstOrDefaultAsync();
        return ServiceResult<string>.Ok(NumberFormat.Write(
            series, periodYear, level?.Programme!.Code ?? "BA", level is null ? "1" : CodeOf(level), Math.Max(last + 1, series.StartNumber)));
    }

    public async Task SaveWithNumberAsync(
        NumberPurpose purpose, AcademicYear year, Level level, Func<string, Task<bool>> isTaken, Action<string> assign)
    {
        var series = await GetAsync(purpose);
        var (period, periodYear) = PeriodOf(series.ResetRule, year.StartDate);
        Task<NumberCounter?> FindAsync() => db.NumberCounters.FirstOrDefaultAsync(c => c.Purpose == purpose && c.Period == period);

        var counter = await FindAsync();
        for (var attempt = 1; ; attempt++)
        {
            if (counter is null)
            {
                db.NumberCounters.Add(counter = new NumberCounter { Purpose = purpose, Period = period });
            }

            var next = Math.Max(counter.LastNumber + 1, series.StartNumber);
            string number;
            while (await isTaken(number = NumberFormat.Write(series, periodYear, level.Programme!.Code, CodeOf(level), next)))
            {
                next++;
            }

            counter.LastNumber = next;
            assign(number);
            try
            {
                await db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateConcurrencyException e) when (attempt < MaxAttempts && e.Entries.Any(entry => entry.Entity == counter))
            {
                // Somebody else took this number first. Nothing of this save is in the database.
                await db.Entry(counter).ReloadAsync();
            }
            catch (DbUpdateException) when (attempt < MaxAttempts && db.Entry(counter).State == EntityState.Added)
            {
                // Perhaps somebody else saved the first number of the period. Any other problem is not ours to hide.
                db.Entry(counter).State = EntityState.Detached;
                counter = await FindAsync();
                if (counter is null)
                {
                    throw;
                }
            }

            await Task.Delay(Random.Shared.Next(5, 40));
        }
    }

    // The part of the time in which numbers run on, and the year to print in them.
    private (string Period, int Year) PeriodOf(ResetRule rule, DateOnly yearStart)
    {
        var today = Today();
        var financial = today.Month >= 4 ? today.Year : today.Year - 1;
        return rule switch
        {
            ResetRule.AcademicYear => ("A" + yearStart.Year.ToString(CultureInfo.InvariantCulture), yearStart.Year),
            ResetRule.FinancialYear => ("F" + financial.ToString(CultureInfo.InvariantCulture), financial),
            _ => ("", yearStart.Year)
        };
    }

    private DateOnly Today() => DateOnly.FromDateTime(AuditService.ToIndia(clock.GetUtcNow().UtcDateTime));

    // A code is optional for a level.
    private static string CodeOf(Level level) => string.IsNullOrEmpty(level.Code) ? level.Order.ToString(CultureInfo.InvariantCulture) : level.Code;

    private static void Apply(NumberSeries series, NumberFormatInput input) =>
        (series.Pattern, series.Digits, series.StartNumber, series.ResetRule) = (input.Pattern.Trim(), input.Digits!.Value, input.StartNumber!.Value, input.ResetRule);
}
