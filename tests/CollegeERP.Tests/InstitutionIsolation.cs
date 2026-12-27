using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed record FixedInstitution(Guid? IdOrNull) : ICurrentInstitution, ICurrentUser
{
    Guid ICurrentInstitution.Id => IdOrNull ?? throw new InvalidOperationException();
    string? ICurrentUser.Id => null;
}

public static class InstitutionIsolation
{
    // Proves that one institution cannot list, open, change or delete a record of another.
    // open: a new context signed in as that institution, or as nobody (null).
    // create: a valid record without InstitutionId. change: edits any of its fields.
    public static async Task VerifyAsync<TEntity>(
        Func<Guid?, AppDbContext> open, Guid owner, Guid other, Func<TEntity> create, Action<TEntity> change)
        where TEntity : class, IInstitutionOwned
    {
        var record = create();
        await using (var db = open(owner))
        {
            db.Add(record);
            await db.SaveChangesAsync();
            Assert.Equal(owner, record.InstitutionId);
        }

        foreach (var stranger in new Guid?[] { other, null })
        {
            await using var db = open(stranger);
            Assert.Empty(await db.Set<TEntity>().ToListAsync());
            Assert.Null(await db.Set<TEntity>().FindAsync(record.Id));
            Assert.Equal(0, await db.Set<TEntity>().ExecuteDeleteAsync());
        }

        // An object that was read elsewhere, with its true institution and with a forged one.
        foreach (var claimed in new[] { owner, other })
        {
            foreach (var state in new[] { EntityState.Modified, EntityState.Deleted })
            {
                TEntity copy;
                await using (var db = open(owner))
                {
                    copy = await db.Set<TEntity>().AsNoTracking().SingleAsync();
                }

                copy.InstitutionId = claimed;
                await using var attacker = open(other);
                attacker.Attach(copy);
                change(copy);
                attacker.Entry(copy).State = state;
                await Assert.ThrowsAnyAsync<Exception>(() => attacker.SaveChangesAsync());
            }
        }

        // Nobody signed in, and a record made for another institution.
        await using (var db = open(null))
        {
            db.Add(create());
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        await using (var db = open(other))
        {
            var foreign = create();
            foreign.InstitutionId = owner;
            db.Add(foreign);
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        await using (var db = open(owner))
        {
            change(await db.Set<TEntity>().SingleAsync());
            await db.SaveChangesAsync();
            db.Remove(await db.Set<TEntity>().SingleAsync());
            await db.SaveChangesAsync();
            Assert.Empty(await db.Set<TEntity>().ToListAsync());
        }
    }
}
