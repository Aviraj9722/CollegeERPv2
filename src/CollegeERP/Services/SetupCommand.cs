using System.ComponentModel.DataAnnotations;
using System.Text;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace CollegeERP.Services;

// "dotnet run -- setup": creates or updates the tables, then creates the first platform admin.
public sealed class SetupCommand(AppDbContext db, UserManager<AppUser> userManager)
{
    public async Task<int> RunAsync()
    {
        var connection = db.Database.GetDbConnection();
        Console.WriteLine($"Database: {connection.Database} on {connection.DataSource}");
        if (await BelongsToAnotherApplicationAsync())
        {
            Console.Error.WriteLine("This database already holds tables of another application. Nothing was changed. "
                + "Check the database name in ConnectionStrings:DefaultConnection.");
            return 1;
        }

        await db.Database.MigrateAsync();
        Console.WriteLine("The tables are up to date.");

        if ((await userManager.GetUsersInRoleAsync(RoleNames.PlatformAdmin)).Count > 0)
        {
            Console.WriteLine("A platform admin already exists, so none was created.");
            return 0;
        }

        Console.WriteLine("Create the first platform admin.");
        var fullName = Ask("Full name: ");
        var email = Ask("Email: ");
        var password = AskPassword("Password (at least 8 characters): ");
        if (fullName.Length is 0 or > 150 || !new EmailAddressAttribute().IsValid(email))
        {
            Console.Error.WriteLine("Enter a full name and a valid email address. Run setup again.");
            return 1;
        }

        return await CreatePlatformAdminAsync(fullName, email, password);
    }

    private async Task<int> CreatePlatformAdminAsync(string fullName, string email, string password)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var admin = new AppUser { UserName = email, Email = email, FullName = fullName };
        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            Console.Error.WriteLine(string.Join(" ", result.Errors.Select(e => e.Description)) + " Run setup again.");
            return 1;
        }

        (await userManager.AddToRoleAsync(admin, RoleNames.PlatformAdmin)).ThrowIfFailed();
        await transaction.CommitAsync();
        Console.WriteLine("The platform admin was created. Start the application and sign in at /admin/login.");
        return 0;
    }

    private async Task<bool> BelongsToAnotherApplicationAsync()
    {
        var creator = db.Database.GetService<IRelationalDatabaseCreator>();
        if (!await creator.ExistsAsync())
        {
            return false;
        }

        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        return applied.Count == 0
            ? await creator.HasTablesAsync()
            : applied.Except(db.Database.GetMigrations()).Any();
    }

    private static string Ask(string label)
    {
        Console.Write(label);
        return Console.ReadLine()?.Trim() ?? "";
    }

    private static string AskPassword(string label)
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
        }

        Console.Write(label);
        var password = new StringBuilder();
        while (Console.ReadKey(intercept: true) is { Key: not ConsoleKey.Enter } key)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                password.Length = Math.Max(0, password.Length - 1);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }

        Console.WriteLine();
        return password.ToString();
    }
}
