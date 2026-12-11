using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ShardSafe.Config;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.CopyEngine;

/// <summary>
/// Robocopy adapter with structured output parsing.
/// </summary>
public class RobocopyAdapter : ICopyEngine
{
    private readonly RetrySettings _retrySettings;
    private readonly ILogger<RobocopyAdapter> _logger;
    private readonly IRetryPolicy _retryPolicy;
    private readonly string _robocopyPath;

    public RobocopyAdapter(RetrySettings retrySettings, ILogger<RobocopyAdapter> logger, IRetryPolicy retryPolicy)
    {
        _retrySettings = retrySettings;
        _logger = logger;
        _retryPolicy = retryPolicy;
        
        // Priority 1: Check for system Robocopy
        if (IsSystemRobocopyAvailable())
        {
            _robocopyPath = "robocopy";
            _logger.LogInformation("Using system Robocopy from PATH");
        }
        // Priority 2: Fall back to bundled Robocopy
        else
        {
            var localRobocopy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Robocopy.exe");
            if (File.Exists(localRobocopy))
            {
                _robocopyPath = localRobocopy;
                _logger.LogInformation("Using bundled Robocopy from Resources folder");
            }
            else
            {
                throw new InvalidOperationException("Robocopy not found in system PATH or Resources folder");
            }
        }
    }

    private bool IsSystemRobocopyAvailable()
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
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

    public async Task<bool> CopyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        // Robocopy works on directories, not individual files
        var sourceDir = Path.GetDirectoryName(sourcePath) ?? sourcePath;
        var fileName = Path.GetFileName(sourcePath);
        var destDir = Path.GetDirectoryName(destPath) ?? destPath;

        var result = await CopyDirectoryAsync(sourceDir, destDir, cancellationToken);
        
        // Check if specific file was copied
        var destFilePath = Path.Combine(destDir, fileName);
        return File.Exists(destFilePath);
    }

    public async Task<CopyResult> CopyDirectoryAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        var result = await _retryPolicy.ExecuteWithRetryAsync(async () =>
        {
            return await ExecuteRobocopyAsync(sourcePath, destPath, cancellationToken);
        }, cancellationToken);

        return result;
    }

    private async Task<CopyResult> ExecuteRobocopyAsync(string sourcePath, string destPath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting robocopy from {SourcePath} to {DestPath}", sourcePath, destPath);

        var args = $@"""{sourcePath}"" ""{destPath}"" /E /COPY:DAT /DCOPY:DAT /FFT /Z /R:{_retrySettings.MaxRetries} /W:1 /XO /XN /XC /BYTES /NP /NDL /TEE";

        var processInfo = new ProcessStartInfo
        {
            FileName = _robocopyPath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var result = new CopyResult();

        await Task.Run(() =>
        {
            using var process = Process.Start(processInfo);
            if (process != null)
            {
                string? line;
                while ((line = process.StandardOutput.ReadLine()) != null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ParseRobocopyLine(line, result);
                }

                process.WaitForExit();
                var exitCode = process.ExitCode;

                // Robocopy exit codes: 0-7 are success, 8+ are errors
                if (exitCode >= 8)
                {
                    _logger.LogWarning("Robocopy exit code {ExitCode}", exitCode);
                    result.FilesFailed++;
                }
            }
        }, cancellationToken);

        _logger.LogInformation("Robocopy completed: {FilesCopied} copied, {FilesSkipped} skipped, {FilesFailed} failed",
            result.FilesCopied, result.FilesSkipped, result.FilesFailed);

        return result;
    }

    private void ParseRobocopyLine(string line, CopyResult result)
    {
        // Parse robocopy output lines
        if (line.Contains("New File") || line.Contains("Newer") || line.Contains("Same") && line.Contains("changed"))
        {
            result.FilesCopied++;
        }
        else if (line.Contains("Same") || line.Contains("Old File"))
        {
            result.FilesSkipped++;
        }
        else if (line.Contains("Mismatch") || line.Contains("Failed"))
        {
            result.FilesFailed++;
            result.Errors.Add(line.Trim());
        }
    }
}

