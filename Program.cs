using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using ShardSafe.Config;
using ShardSafe.Core;
using ShardSafe.Core.Interfaces;
using ShardSafe.CopyEngine;
using ShardSafe.Discovery;
using ShardSafe.Logging;
using ShardSafe.Orchestration;
using ShardSafe.SpaceCheck;
using ShardSafe.Verification;

var services = new ServiceCollection();
var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShardSafe", "Logs");

LoggingExtensions.ConfigureSerilog(services, logDir);

services.AddLogging(builder =>
{
    builder.AddSerilog();
});

// Configure services
var tempLogger = services.BuildServiceProvider().GetRequiredService<ILoggerFactory>().CreateLogger<Program>();
var config = ConfigLoader.LoadFromFile(BackupConfiguration.DefaultConfigPath, tempLogger);

// Register all services
services.AddSingleton(config);
// Register nested configuration objects as separate services for DI
services.AddSingleton(sp => config.Retry);
services.AddSingleton(sp => config.Throttle);
services.AddSingleton(sp => config.DefaultExclusions);
services.AddSingleton(sp => config.Credentials);
services.AddSingleton(sp => config.Logging);
services.AddSingleton<IFilterService, FilterService>();
services.AddSingleton<IHasher, Sha256Hasher>();
services.AddSingleton<IRetryPolicy, RetryPolicy>();
services.AddSingleton<IPathEnumerator, PathEnumerator>();
services.AddSingleton<IDiscoveryService, DiscoveryService>();
services.AddSingleton<ISpaceEstimator, SpaceEstimator>();
services.AddSingleton<ISpaceChecker, SpaceChecker>();
services.AddSingleton<DotNetCopyEngine>();
services.AddSingleton<CopyOrchestrator>();
services.AddSingleton<IVerifier, Verifier>();
services.AddSingleton<BackupOrchestrator>();

var logger = services.BuildServiceProvider().GetRequiredService<ILogger<Program>>();

logger.LogInformation("ShardSafe Backup Orchestrator starting");
logger.LogInformation("Version 1.0.0");

try
{
    var orchestrator = services.BuildServiceProvider().GetRequiredService<BackupOrchestrator>();
    var exitCode = await orchestrator.RunAsync();

    logger.LogInformation("ShardSafe completed with exit code {ExitCode}", exitCode);
    LoggingExtensions.CleanupSerilog();
    
    Environment.Exit(exitCode);
}
catch (Exception ex)
{
    logger.LogError(ex, "Fatal error");
    LoggingExtensions.CleanupSerilog();
    Environment.Exit(2);
}
