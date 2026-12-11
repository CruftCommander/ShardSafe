using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.SpaceCheck;

/// <summary>
/// Estimates required space using robocopy /L /BYTES with fallback to enumeration.
/// </summary>
public class SpaceEstimator : ISpaceEstimator
{
    private readonly ILogger<SpaceEstimator> _logger;
    private readonly IPathEnumerator _pathEnumerator;

    public SpaceEstimator(ILogger<SpaceEstimator> logger, IPathEnumerator pathEnumerator)
    {
        _logger = logger;
        _pathEnumerator = pathEnumerator;
    }

    public async Task<EstimateResult> EstimateAsync(List<string> sourcePaths, string? existingDestinationPath = null)
    {
        // Try robocopy first (preferred method)
        var robocopyResult = await TryRobocopyEstimateAsync(sourcePaths, existingDestinationPath);
        if (robocopyResult != null && robocopyResult.TotalBytes > 0)
        {
            _logger.LogInformation("Estimated {TotalBytes:N0} bytes using robocopy", robocopyResult.TotalBytes);
            return robocopyResult;
        }

        // Fallback to enumeration
        _logger.LogInformation("Falling back to enumeration method");
        return await EstimateByEnumerationAsync(sourcePaths);
    }

    private async Task<EstimateResult?> TryRobocopyEstimateAsync(List<string> sourcePaths, string? existingDestinationPath)
    {
        if (!RobocopyExists())
        {
            _logger.LogWarning("Robocopy not found, skipping robocopy estimate");
            return null;
        }

        try
        {
            // Use a temporary destination path for estimation
            var tempDest = existingDestinationPath ?? @"C:\Windows\Temp\ShardSafe_Estimate_" + Guid.NewGuid().ToString("N")[..8];

            long totalBytes = 0;
            int fileCount = 0;

            foreach (var sourcePath in sourcePaths)
            {
                if (!Directory.Exists(sourcePath))
                {
                    _logger.LogWarning("Source path does not exist: {SourcePath}", sourcePath);
                    continue;
                }

                var result = await ExecuteRobocopyEstimateAsync(sourcePath, tempDest);
                totalBytes += result.TotalBytes;
                fileCount += result.FileCount;
            }

            return new EstimateResult
            {
                TotalBytes = totalBytes,
                FileCount = fileCount,
                Method = "Robocopy"
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Robocopy estimation failed, falling back to enumeration");
            return null;
        }
    }

    private async Task<EstimateResult> ExecuteRobocopyEstimateAsync(string sourcePath, string destPath)
    {
        var processInfo = new ProcessStartInfo
        {
            FileName = "robocopy",
            Arguments = $"\"{sourcePath}\" \"{destPath}\" /L /BYTES /E /XO /XN /XC /NJH /NP /NJS",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        long totalBytes = 0;
        int fileCount = 0;

        await Task.Run(() =>
        {
            using var process = Process.Start(processInfo);
            if (process != null)
            {
                string? line;
                while ((line = process.StandardOutput.ReadLine()) != null)
                {
                    // Robocopy /L output format: "    New File         12345678    filename.txt"
                    var match = Regex.Match(line, @"^\s+(\S+)\s+(\S+)\s+(.+)$");
                    if (match.Success && (match.Groups[1].Value == "New" || match.Groups[1].Value.StartsWith("Newer")))
                    {
                        if (long.TryParse(match.Groups[2].Value, out var size))
                        {
                            totalBytes += size;
                            fileCount++;
                        }
                    }
                }

                process.WaitForExit();
            }
        });

        _logger.LogDebug("Robocopy estimate for {SourcePath}: {TotalBytes:N0} bytes, {FileCount} files", sourcePath, totalBytes, fileCount);

        return new EstimateResult
        {
            TotalBytes = totalBytes,
            FileCount = fileCount,
            Method = "Robocopy"
        };
    }

    private async Task<EstimateResult> EstimateByEnumerationAsync(List<string> sourcePaths)
    {
        long totalBytes = 0;
        int fileCount = 0;

        var allFiles = await _pathEnumerator.EnumerateFilesAsync(sourcePaths);

        foreach (var file in allFiles)
        {
            totalBytes += file.Size;
            fileCount++;
        }

        return new EstimateResult
        {
            TotalBytes = totalBytes,
            FileCount = fileCount,
            Method = "Enumerator"
        };
    }

    private bool RobocopyExists()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "robocopy",
                Arguments = "/?",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (process != null)
            {
                process.WaitForExit(1000);
                return process.ExitCode != -1;
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    public async Task<List<string>> GetAllFilesForStatsAsync(List<string> sourcePaths, CancellationToken cancellationToken = default)
    {
        var allFiles = await _pathEnumerator.EnumerateFilesAsync(sourcePaths, cancellationToken);
        return allFiles.Select(f => f.FullPath).ToList();
    }
}

