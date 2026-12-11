using Microsoft.Extensions.Logging;
using ShardSafe.CopyEngine;

namespace ShardSafe.CopyEngine;

/// <summary>
/// Orchestrates copy operations using the .NET copy engine with filtering and safety features.
/// </summary>
public class CopyOrchestrator
{
    private readonly ICopyEngine _dotNetEngine;
    private readonly ILogger<CopyOrchestrator> _logger;

    public CopyOrchestrator(
        DotNetCopyEngine dotNetEngine,
        ILogger<CopyOrchestrator> logger)
    {
        _dotNetEngine = dotNetEngine;
        _logger = logger;
        
        _logger.LogInformation("Using .NET copy engine with filtering and safety features");
    }

    public async Task<CopyResult> CopyDirectoryAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        return await _dotNetEngine.CopyDirectoryAsync(sourcePath, destPath, cancellationToken);
    }

    public async Task<bool> CopyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        return await _dotNetEngine.CopyFileAsync(sourcePath, destPath, cancellationToken);
    }
}

