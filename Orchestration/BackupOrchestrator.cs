using Microsoft.Extensions.Logging;
using ShardSafe.Config;
using ShardSafe.Core;
using ShardSafe.Core.Interfaces;
using ShardSafe.CopyEngine;
using ShardSafe.Discovery;
using ShardSafe.Logging;
using ShardSafe.SpaceCheck;
using ShardSafe.Verification;

namespace ShardSafe.Orchestration;

/// <summary>
/// Orchestrates backup run lifecycle from validation to completion.
/// </summary>
public class BackupOrchestrator
{
    private readonly BackupConfiguration _config;
    private readonly IDiscoveryService _discoveryService;
    private readonly ISpaceEstimator _spaceEstimator;
    private readonly ISpaceChecker _spaceChecker;
    private readonly CopyOrchestrator _copyOrchestrator;
    private readonly IVerifier _verifier;
    private readonly ILogger<BackupOrchestrator> _logger;

    public BackupOrchestrator(
        BackupConfiguration config,
        IDiscoveryService discoveryService,
        ISpaceEstimator spaceEstimator,
        ISpaceChecker spaceChecker,
        CopyOrchestrator copyOrchestrator,
        IVerifier verifier,
        ILogger<BackupOrchestrator> logger)
    {
        _config = config;
        _discoveryService = discoveryService;
        _spaceEstimator = spaceEstimator;
        _spaceChecker = spaceChecker;
        _copyOrchestrator = copyOrchestrator;
        _verifier = verifier;
        _logger = logger;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting ShardSafe backup operation");
            
            // Notify user where backups will be destined
            _logger.LogInformation("Backups will be saved to: {BackupTarget}", _config.BackupTarget);
            Console.WriteLine($"\nBackup Destination: {_config.BackupTarget}");
            Console.WriteLine($"Source Paths: {string.Join(", ", _config.SourcePaths)}");
            Console.WriteLine();

            // Discovery phase
            await RunDiscoveryAsync(cancellationToken);

            // Estimation phase
            var estimate = await _spaceEstimator.EstimateAsync(_config.SourcePaths, null);
            _logger.LogInformation("Estimated space required: {TotalBytes:N0} bytes ({TotalGB:N2} GB)", 
                estimate.TotalBytes, estimate.TotalBytes / (1024.0 * 1024.0 * 1024.0));
            
            // Debug: Show file extension statistics
            var allFiles = await _spaceEstimator.GetAllFilesForStatsAsync(_config.SourcePaths);
            var extensionStats = FileExtensionAnalyzer.AnalyzeExtensions(allFiles);
            var topExtensions = extensionStats.OrderByDescending(kvp => kvp.Value).Take(15);
            _logger.LogDebug("File extension statistics (top 15):");
            foreach (var kvp in topExtensions)
            {
                _logger.LogDebug("  {Extension}: {Count:N0} files", kvp.Key, kvp.Value);
            }

            // Space check phase
            await CheckSpaceAsync(estimate, cancellationToken);

            // Copy phase
            var copyResult = await RunCopyAsync(cancellationToken);

            // Verification phase
            var verifyResult = await RunVerificationAsync(cancellationToken);

            // Summary phase
            await GenerateSummaryAsync(copyResult, verifyResult, cancellationToken);

            // Determine exit code
            var exitCode = DetermineExitCode(copyResult, verifyResult);
            _logger.LogInformation("Backup completed with exit code {ExitCode}", exitCode);

            return exitCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error during backup operation");
            return 2;
        }
    }

    private async Task RunDiscoveryAsync(CancellationToken cancellationToken)
    {
        if (_config.SourcePaths.Count > 0)
        {
            _logger.LogInformation("Source paths already configured, skipping discovery");
            return;
        }

        _logger.LogInformation("Running discovery to find important paths");
        var discoveredPaths = await _discoveryService.DiscoverPathsAsync();
        
        _config.SourcePaths = discoveredPaths
            .Where(p => p.Recommended)
            .Select(p => p.Path)
            .ToList();

        _logger.LogInformation("Discovered {Count} recommended source paths", _config.SourcePaths.Count);
    }

    private async Task CheckSpaceAsync(EstimateResult estimate, CancellationToken cancellationToken)
    {
        var requiredBytes = estimate.TotalBytes;
        var requiredWithHeadroom = requiredBytes * (1 + _config.HeadroomPercent / 100.0);

        _logger.LogInformation("Checking free space at destination: {BackupTarget}", _config.BackupTarget);

        var freeBytes = await _spaceChecker.GetFreeBytesAsync(_config.BackupTarget);

        if (freeBytes < requiredWithHeadroom)
        {
            var errorMsg = $"Insufficient space: required {requiredWithHeadroom:N0} bytes ({requiredWithHeadroom / (1024.0 * 1024.0 * 1024.0):N2} GB), " +
                          $"free {freeBytes:N0} bytes ({freeBytes / (1024.0 * 1024.0 * 1024.0):N2} GB)";
            _logger.LogError(errorMsg);
            throw new InvalidOperationException(errorMsg);
        }

        _logger.LogInformation("Space check passed: {FreeBytes:N0} bytes available", freeBytes);
    }

    private async Task<CopyResult> RunCopyAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting copy phase");

        var copyResult = new CopyResult();

        foreach (var sourcePath in _config.SourcePaths)
        {
            if (!Directory.Exists(sourcePath))
            {
                _logger.LogWarning("Source path does not exist: {SourcePath}", sourcePath);
                continue;
            }

            var destPath = Path.Combine(_config.BackupTarget, Path.GetFileName(sourcePath));

            try
            {
                var result = await _copyOrchestrator.CopyDirectoryAsync(sourcePath, destPath, cancellationToken);
                
                copyResult.FilesCopied += result.FilesCopied;
                copyResult.FilesSkipped += result.FilesSkipped;
                copyResult.FilesFailed += result.FilesFailed;
                copyResult.Errors.AddRange(result.Errors);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error copying {SourcePath}", sourcePath);
                copyResult.FilesFailed++;
                copyResult.Errors.Add($"Error copying {sourcePath}: {ex.Message}");
            }
        }

        return copyResult;
    }

    private async Task<VerificationResult> RunVerificationAsync(CancellationToken cancellationToken)
    {
        if (_config.VerificationMode == VerificationMode.PostCopy)
        {
            _logger.LogInformation("Starting post-copy verification phase");
            
            var verifyResult = new VerificationResult();

            foreach (var sourcePath in _config.SourcePaths)
            {
                var destPath = Path.Combine(_config.BackupTarget, Path.GetFileName(sourcePath));

                if (!Directory.Exists(destPath))
                {
                    continue;
                }

                var result = await _verifier.VerifyBackupAsync(sourcePath, destPath, cancellationToken);
                
                verifyResult.Verified += result.Verified;
                verifyResult.Mismatched += result.Mismatched;
                verifyResult.Errors.AddRange(result.Errors);
            }

            return verifyResult;
        }
        else
        {
            // Inline verification happens during copy
            _logger.LogInformation("Using inline verification (no separate post-copy phase)");
            return new VerificationResult { Verified = 0, Mismatched = 0 };
        }
    }

    private async Task GenerateSummaryAsync(CopyResult copyResult, VerificationResult verifyResult, CancellationToken cancellationToken)
    {
        var summaryPath = Path.Combine(_config.BackupTarget, $"BackupSummary_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        
        var summary = $@"ShardSafe Backup Summary
========================
Run ID: {Guid.NewGuid()}
Host: {Environment.MachineName}
User: {Environment.UserName}
Start: {DateTime.Now:yyyy-MM-dd HH:mm:ss}

Target: {_config.BackupTarget}

Results:
  Files Copied: {copyResult.FilesCopied:N0}
  Files Skipped: {copyResult.FilesSkipped:N0}
  Files Failed: {copyResult.FilesFailed:N0}
  
Verification:
  Files Verified: {verifyResult.Verified:N0}
  Files Mismatched: {verifyResult.Mismatched:N0}
  
Errors: {copyResult.Errors.Count + verifyResult.Errors.Count}
";

        await File.WriteAllTextAsync(summaryPath, summary, cancellationToken);
        _logger.LogInformation("Summary written to {SummaryPath}", summaryPath);
    }

    private int DetermineExitCode(CopyResult copyResult, VerificationResult verifyResult)
    {
        if (copyResult.FilesFailed > 0 || verifyResult.Mismatched > 0 || copyResult.Errors.Count > 0)
        {
            return 1; // Warnings
        }

        return 0; // Success
    }
}

