using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class AuditService(AppDbContext db, ICurrentInstitution institution) : IAuditService
{
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    public static DateTime ToIndia(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), India);

    public async Task<IReadOnlyList<HistoryItem>> GetHistoryAsync<TEntity>(string id)
    {
        var entity = typeof(TEntity).Name;
        var entries = await db.AuditEntries.AsNoTracking()
            .Where(e => e.Entity == entity && e.EntityId == id)
            .OrderByDescending(e => e.Id)
            .Select(e => new { Entry = e, Actor = db.Users.Where(u => u.Id == e.ActorId).Select(u => u.FullName).FirstOrDefault() })
            .ToListAsync();
        var changes = entries.Select(e => AuditTrail.Read(e.Entry.Changes)).ToList();
        var names = await GetNamesAsync(changes.SelectMany(c => c.Values).SelectMany(c => new[] { c.Old, c.New }));
        AuditChange Named(AuditChange change) => new(
            change.Old is null ? null : names.GetValueOrDefault(change.Old, change.Old),
            change.New is null ? null : names.GetValueOrDefault(change.New, change.New));
        return entries.Zip(changes, (e, c) => new HistoryItem(
            ToIndia(e.Entry.CreatedUtc), e.Actor, e.Entry.Action, c.ToDictionary(f => f.Key, f => Named(f.Value)))).ToList();
    }

    // Links are recorded as IDs, which say nothing to a reader.
    private async Task<Dictionary<string, string>> GetNamesAsync(IEnumerable<string?> values)
    {
        var ids = values.Where(v => Guid.TryParse(v, out _)).Select(v => Guid.Parse(v!)).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var records = await db.AcademicYears.Where(y => ids.Contains(y.Id)).Select(y => new { y.Id, y.Name })
            .Concat(db.Levels.Where(l => ids.Contains(l.Id)).Select(l => new { l.Id, Name = l.Programme!.Name + ", " + l.Name }))
            .Concat(db.Programmes.Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name }))
            .Concat(db.Sections.Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.Name }))
            .Concat(db.Subjects.Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.Name }))
            .Concat(db.SubjectGroups.Where(g => ids.Contains(g.Id)).Select(g => new { g.Id, g.Name }))
            .Concat(db.CustomFields.Where(f => ids.Contains(f.Id)).Select(f => new { f.Id, Name = f.Label }))
            .ToListAsync();
        var userIds = ids.Select(i => i.ToString()).ToList();
        var users = await db.Users.Where(u => u.InstitutionId == institution.IdOrNull && userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName }).ToListAsync();
        return records.Select(r => (Id: r.Id.ToString(), r.Name)).Concat(users.Select(u => (u.Id, Name: u.FullName)))
            .ToDictionary(r => r.Id, r => r.Name);
    }
}
