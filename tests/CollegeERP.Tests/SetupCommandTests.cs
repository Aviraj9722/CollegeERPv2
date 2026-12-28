using CollegeERP.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace CollegeERP.Tests;

public sealed class SetupCommandTests
{
    [Fact]
    public async Task Second_platform_admin_is_refused()
    {
        using var app = await TestApp.StartAsync();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
        // The migrations are for SQL Server. The test database already has the tables, so mark them as applied.
        var history = db.GetService<IHistoryRepository>();
        await db.Database.ExecuteSqlRawAsync(history.GetCreateScript());
        foreach (var migration in db.Database.GetMigrations())
        {
            await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new HistoryRow(migration, "8")));
        }

        var (input, output, before) = (Console.In, Console.Out, await db.Users.CountAsync());
        using var written = new StringWriter();
        try
        {
            // Good answers, which would create an admin if the command asked for them.
            Console.SetIn(new StringReader("Second\nsecond@example.com\na good password\n"));
            Console.SetOut(written);
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<SetupCommand>().RunAsync());
        }
        finally
        {
            Console.SetIn(input);
            Console.SetOut(output);
        }

        Assert.Contains("A platform admin already exists, so none was created.", written.ToString());
        Assert.Equal(before, await db.Users.CountAsync());
    }
}
