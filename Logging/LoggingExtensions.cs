using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace ShardSafe.Logging;

/// <summary>
/// Extension methods for setting up Serilog logging.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Configure Serilog with console, file, and JSON sinks.
    /// </summary>
    public static void ConfigureSerilog(IServiceCollection services, string logDirectory)
    {
        // Ensure log directory exists
        if (!Directory.Exists(logDirectory))
        {
            Directory.CreateDirectory(logDirectory);
        }

        var runId = Guid.NewGuid().ToString();
        var hostname = Environment.MachineName;
        var username = Environment.UserName;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("RunId", runId)
            .Enrich.WithProperty("Host", hostname)
            .Enrich.WithProperty("User", username)
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code)
            .WriteTo.File(
                path: Path.Combine(logDirectory, "ShardSafe_.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 31,
                outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File(
                formatter: new CompactJsonFormatter(),
                path: Path.Combine(logDirectory, "ShardSafe_.jsonl"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 31)
            .CreateLogger();

        services.AddLogging(builder =>
        {
            builder.AddSerilog();
        });
    }

    /// <summary>
    /// Cleanup Serilog on application exit.
    /// </summary>
    public static void CleanupSerilog()
    {
        Log.CloseAndFlush();
    }
}

