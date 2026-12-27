using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CollegeERP.Tests;

public sealed class ConfigurationTests
{
    [Theory]
    [InlineData("ConnectionStrings:DefaultConnection", null)]
    [InlineData("IdentityNumbers:Key", null)]
    [InlineData("IdentityNumbers:Key", "do-not-show")]
    [InlineData("FileStorage:Folder", null)]
    [InlineData("FileStorage:Folder", "relative")]
    public async Task Missing_setting_stops_startup_and_is_named(string setting, string? value)
    {
        var start = new ProcessStartInfo("dotnet", $"\"{Path.Combine(AppContext.BaseDirectory, "CollegeERP.dll")}\"")
        {
            WorkingDirectory = AppContext.BaseDirectory, RedirectStandardError = true, RedirectStandardOutput = true
        };
        // Production does not read the user secrets of this computer.
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__DefaultConnection"] = "Server=nowhere";
        start.Environment["IdentityNumbers__Key"] = Convert.ToBase64String(new byte[32]);
        start.Environment["FileStorage__Folder"] = Path.GetTempPath();
        start.Environment[setting.Replace(":", "__")] = value;
        start.Environment["ConnectionStrings__Other"] = "Password=do-not-show";
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await process.WaitForExitAsync(limit.Token);

        Assert.Equal(1, process.ExitCode);
        Assert.Contains(setting, error);
        Assert.DoesNotContain("do-not-show", error + await output);
    }

    [Fact]
    public async Task Unexpected_failure_shows_a_reference_that_is_also_in_the_log()
    {
        using var app = await TestApp.StartAsync();
        var log = new MemoryLog();
        await using var production = app.WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log)));
        var browser = new Browser(production.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        }));
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync("ALTER TABLE AspNetUsers RENAME TO Gone"));

        var response = await browser.LoginAsync("AAA", "office", "some password");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var reference = Regex.Match(html, "Reference: ([0-9a-f]{32})").Groups[1].Value;
        Assert.NotEmpty(reference);
        Assert.DoesNotContain("AspNetUsers", html);
        Assert.DoesNotContain("Exception", html);
        Assert.Contains(log.Entries, e => e.Contains(reference) && e.Contains("no such table: AspNetUsers"));
    }

    private sealed class MemoryLog : ILoggerProvider, ILogger
    {
        public ConcurrentBag<string> Entries { get; } = [];
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add(formatter(state, exception) + exception);
        public void Dispose() { }
    }
}
