using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

// The only place that looks at the type of an institution, and only to suggest a starting setup.
public sealed class StartingSetupService(
    AppDbContext db, ICurrentInstitution institution, IModuleService modules, IInstitutionSettings settings,
    IStringLocalizer<SharedResource> localizer) : IStartingSetupService
{
    public async Task<SetupPage> GetPageAsync()
    {
        var words = await settings.GetWordsAsync();
        var steps = new List<SetupStep>
        {
            new(localizer["Add an academic year"], await db.AcademicYears.AnyAsync(y => !y.IsClosed), "/setup/years"),
            new(localizer["Add at least one {0} with one {1}", words[Word.Programme], words[Word.Level]],
                await db.Levels.AnyAsync(l => l.IsActive && l.Programme!.IsActive), "/setup/programmes")
        };
        if (!(await modules.GetEnabledAsync(institution.Id)).Contains(Module.Students))
        {
            steps.Add(new(localizer["Ask your platform admin to switch on the Students module"], false, null));
        }

        var type = await db.Institutions.Where(i => i.Id == institution.Id).Select(i => i.Type).SingleAsync();
        return new SetupPage(steps, !await db.Students.AnyAsync(), StartingSetup.All.FirstOrDefault(s => s.Type == type)?.Key);
    }

    public async Task<ServiceResult<StartingSetup>> ApplyAsync(string key)
    {
        if (StartingSetup.All.FirstOrDefault(s => s.Key == key) is not { } setup)
        {
            return ServiceResult<StartingSetup>.NotFound();
        }

        if (await db.Students.AnyAsync())
        {
            return ServiceResult<StartingSetup>.Fail("There are already students, so a starting setup can no longer be used. Change the setup on its own pages.");
        }

        var ownWords = await settings.GetOwnWordsAsync();
        db.AddRange(setup.In(localizer).Where(w => w.Value is not null && !ownWords.ContainsKey(w.Key)).Select(w => new InstitutionLabel { Word = w.Key, Text = w.Value! }));

        var patterns = await db.TermPatterns.ToListAsync();
        var openYears = await db.AcademicYears.Where(y => !y.IsClosed).ToListAsync();
        foreach (var (name, termCount) in setup.TermPatterns.Where(p => !patterns.Any(o => Same(o.Name, p.Name))))
        {
            var pattern = new TermPattern { Name = name, TermCount = termCount };
            patterns.Add(pattern);
            db.Add(pattern);
            db.AddRange(openYears.SelectMany(y => AcademicYearService.CreateTerms(y, pattern)));
        }

        var codes = await db.Programmes.Select(p => p.Code).ToListAsync();
        foreach (var start in setup.Programmes.Where(p => !codes.Contains(p.Code, StringComparer.OrdinalIgnoreCase)))
        {
            var programme = new Programme { Name = start.Name, Code = start.Code, TermPatternId = patterns.First(p => Same(p.Name, start.TermPattern)).Id };
            programme.Levels.AddRange(start.Levels.Select((l, i) =>
                new Level { Name = l.Name, Code = l.Code, Order = i + 1, IsFinal = i == start.Levels.Count - 1 }));
            db.Add(programme);
        }

        var values = await db.LookupValues.ToListAsync();
        foreach (var (list, names) in setup.Lists)
        {
            var own = values.Where(v => v.List == list).ToList();
            var order = own.Select(v => v.Order).DefaultIfEmpty().Max();
            db.AddRange(names.Where(n => !own.Any(v => Same(v.Value, n))).Select(n => new LookupValue { List = list, Value = n, Order = ++order }));
        }

        await db.SaveChangesAsync();
        return ServiceResult<StartingSetup>.Ok(setup);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
