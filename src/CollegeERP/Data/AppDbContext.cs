using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Institution> Institutions => Set<Institution>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Institution>(institution =>
        {
            institution.HasIndex(i => i.Code).IsUnique();
            institution.Property(i => i.Type).HasConversion<string>().HasMaxLength(30);
        });

        builder.Entity<AppUser>(user =>
        {
            user.HasOne(u => u.Institution).WithMany().HasForeignKey(u => u.InstitutionId).OnDelete(DeleteBehavior.Restrict);
            user.HasIndex(u => new { u.InstitutionId, u.LoginName }).IsUnique();
        });

        builder.Entity<IdentityRole>().HasData(
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0001", RoleNames.PlatformAdmin),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0002", RoleNames.Administrator),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0003", RoleNames.Accountant),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0004", RoleNames.Staff));
    }

    private static IdentityRole Role(string id, string name) =>
        new(name) { Id = id, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id };
}
