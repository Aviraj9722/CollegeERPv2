using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit.Sdk;

namespace CollegeERP.Tests;

// Uses a small entity of its own, so the rules are tested apart from any feature.
public sealed class InstitutionIsolationTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _a = Guid.NewGuid();
    private readonly Guid _b = Guid.NewGuid();

    [Fact]
    public async Task Owned_records_are_limited_to_their_institution()
    {
        await StartAsync(id => new NoteContext(Options(), new FixedInstitution(id)));
        await InstitutionIsolation.VerifyAsync(
            id => new NoteContext(Options(), new FixedInstitution(id)), _a, _b, () => new Note { Text = "first" }, n => n.Text = "second");
    }

    [Fact]
    public async Task Helper_fails_when_the_filter_is_off()
    {
        await StartAsync(id => new UnfilteredContext(Options(), new FixedInstitution(id)));
        await Assert.ThrowsAnyAsync<XunitException>(() => InstitutionIsolation.VerifyAsync(
            id => new UnfilteredContext(Options(), new FixedInstitution(id)), _a, _b, () => new Note { Text = "first" }, n => n.Text = "second"));
    }

    [Fact]
    public async Task Changes_to_owned_records_are_audited_in_the_same_save()
    {
        await StartAsync(id => new NoteContext(Options(), new FixedInstitution(id)));
        await using var db = new NoteContext(Options(), new FixedInstitution(_a));
        var note = new Note { Text = "first" };
        db.Add(note);
        await db.SaveChangesAsync();
        note.Text = "दुसरे";
        await db.SaveChangesAsync();
        db.Remove(note);
        await db.SaveChangesAsync();

        var entries = await db.AuditEntries.Where(e => e.EntityId == note.Id.ToString()).OrderBy(e => e.Id).ToListAsync();
        Assert.Equal([AuditAction.Created, AuditAction.Updated, AuditAction.Deleted], entries.Select(e => e.Action));
        Assert.Equal(new AuditChange("first", "दुसरे"), AuditTrail.Read(entries[1].Changes)["Text"]);

        // A refused save leaves no entry behind, and entries themselves cannot be touched.
        db.Add(new Note { Id = Guid.NewGuid(), Text = null! });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.DoesNotContain(db.ChangeTracker.Entries<AuditEntry>(), e => e.State == EntityState.Added);
        db.ChangeTracker.Clear();
        db.Remove(await db.AuditEntries.FirstAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());

        await using var other = new NoteContext(Options(), new FixedInstitution(_b));
        Assert.DoesNotContain(await other.AuditEntries.ToListAsync(), e => e.EntityId == note.Id.ToString());
    }

    public void Dispose() => _connection.Dispose();

    private DbContextOptions<AppDbContext> Options() =>
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;

    private async Task StartAsync(Func<Guid?, AppDbContext> open)
    {
        _connection.Open();
        await using var db = open(null);
        await db.Database.EnsureCreatedAsync();
        db.Institutions.AddRange(
            new Institution { Id = _a, Code = "AAA", Name = "A" }, new Institution { Id = _b, Code = "BBB", Name = "B" });
        await db.SaveChangesAsync();
    }

    private sealed class Note : IInstitutionOwned
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public Guid InstitutionId { get; set; }
        public required string Text { get; set; }
    }

    private class NoteContext(DbContextOptions<AppDbContext> options, FixedInstitution current) : AppDbContext(options, current, current)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Note>();
            base.OnModelCreating(builder);
        }
    }

    private sealed class UnfilteredContext(DbContextOptions<AppDbContext> options, FixedInstitution current) : NoteContext(options, current)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Note>().HasQueryFilter(null);
        }
    }
}
