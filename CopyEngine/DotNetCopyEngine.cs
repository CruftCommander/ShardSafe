using Microsoft.Extensions.Logging;
using ShardSafe.Config;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.CopyEngine;

/// <summary>
/// .NET fallback copy engine with retries and metadata preservation.
/// </summary>
public class DotNetCopyEngine : ICopyEngine
{
    private readonly RetrySettings _retrySettings;
    private readonly BackupConfiguration _config;
    private readonly IFilterService _filterService;
    private readonly ILogger<DotNetCopyEngine> _logger;
    private readonly IRetryPolicy _retryPolicy;

    public DotNetCopyEngine(
        RetrySettings retrySettings, 
        BackupConfiguration config,
        IFilterService filterService,
        ILogger<DotNetCopyEngine> logger, 
        IRetryPolicy retryPolicy)
    {
        _retrySettings = retrySettings;
        _config = config;
        _filterService = filterService;
        _logger = logger;
        _retryPolicy = retryPolicy;
    }

    public async Task<bool> CopyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath))
        {
            _logger.LogWarning("Source file does not exist: {SourcePath}", sourcePath);
            return false;
        }

        // Apply filters
        if (!_filterService.ShouldInclude(sourcePath))
        {
            _logger.LogTrace("File excluded by filter: {SourcePath}", sourcePath);
            return false;
        }

        // Check max file size
        if (_config.MaxFileSizeMB > 0)
        {
            try
            {
                var fileInfo = new System.IO.FileInfo(sourcePath);
                var maxBytes = _config.MaxFileSizeMB * 1024L * 1024L;
                if (fileInfo.Length > maxBytes)
                {
                    _logger.LogDebug("File exceeds max size ({Size} MB): {SourcePath}", fileInfo.Length / (1024.0 * 1024.0), sourcePath);
                    return false;
                }
            }
            catch
            {
                // Ignore errors when checking file size
            }
        }

        return await _retryPolicy.ExecuteWithRetryAsync(async () =>
        {
            return await ExecuteFileCopyAsync(sourcePath, destPath, cancellationToken);
        }, cancellationToken);
    }

    public async Task<CopyResult> CopyDirectoryAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(sourcePath))
        {
            _logger.LogWarning("Source directory does not exist: {SourcePath}", sourcePath);
            return new CopyResult();
        }

        var result = new CopyResult();

        await Task.Run(() =>
        {
            CopyDirectoryRecursive(sourcePath, destPath, result, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Directory copy completed: {FilesCopied} copied, {FilesSkipped} skipped, {FilesFailed} failed",
            result.FilesCopied, result.FilesSkipped, result.FilesFailed);

        return result;
    }

    private async Task<bool> ExecuteFileCopyAsync(string sourcePath, string destPath, CancellationToken cancellationToken)
    {
        try
        {
            // Ensure destination directory exists
            var destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            // Check if file needs copying
            if (File.Exists(destPath))
            {
                var sourceInfo = new System.IO.FileInfo(sourcePath);
                var destInfo = new System.IO.FileInfo(destPath);

                // Skip if destination is newer or same size
                if (destInfo.LastWriteTime >= sourceInfo.LastWriteTime && destInfo.Length == sourceInfo.Length)
                {
                    _logger.LogDebug("Skipping unchanged file: {SourcePath}", sourcePath);
                    return false;
                }
            }

            // Copy with metadata preservation
            using (var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, useAsync: true))
            using (var destStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, useAsync: true))
            {
                await sourceStream.CopyToAsync(destStream, cancellationToken);
            }

            // Preserve timestamps
            var sourceInfo2 = new System.IO.FileInfo(sourcePath);
            var destInfo2 = new System.IO.FileInfo(destPath);

            destInfo2.CreationTimeUtc = sourceInfo2.CreationTimeUtc;
            destInfo2.LastWriteTimeUtc = sourceInfo2.LastWriteTimeUtc;
            destInfo2.LastAccessTimeUtc = sourceInfo2.LastAccessTimeUtc;

            _logger.LogDebug("Copied file: {SourcePath} -> {DestPath}", sourcePath, destPath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error copying file {SourcePath} to {DestPath}", sourcePath, destPath);
            throw;
        }
    }

    private void CopyDirectoryRecursive(string sourceDir, string destDir, CopyResult result, CancellationToken cancellationToken)
    {
        try
        {
            // Check if this is a junction point or symbolic link
            if (IsJunctionPoint(sourceDir))
            {
                _logger.LogDebug("Skipping junction point: {SourceDir}", sourceDir);
                return;
            }

            Directory.CreateDirectory(destDir);

            // Copy files
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var fileName = Path.GetFileName(file);
                var destPath = Path.Combine(destDir, fileName);

                try
                {
                    var copied = CopyFileAsync(file, destPath, cancellationToken).Result;
                    if (copied)
                    {
                        result.FilesCopied++;
                    }
                    else
                    {
                        result.FilesSkipped++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error copying file {File}", file);
                    result.FilesFailed++;
                    result.Errors.Add($"Error copying {file}: {ex.Message}");
                }
            }

            // Copy subdirectories
            foreach (var subDir in Directory.GetDirectories(sourceDir))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var dirName = Path.GetFileName(subDir);
                
                // Skip hidden directories if configured
                if (_config.ExcludeHidden && dirName.StartsWith('.'))
                {
                    _logger.LogTrace("Skipping hidden directory: {SubDir}", subDir);
                    continue;
                }

                var destSubDir = Path.Combine(destDir, dirName);

                try
                {
                    CopyDirectoryRecursive(subDir, destSubDir, result, cancellationToken);
                }
                catch (UnauthorizedAccessException)
                {
                    _logger.LogWarning("Access denied to directory: {SubDir}", subDir);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error copying subdirectory {SubDir}", subDir);
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Access denied to directory: {SourceDir}", sourceDir);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error copying directory {SourceDir} to {DestDir}", sourceDir, destDir);
        }
    }

    private bool IsJunctionPoint(string path)
    {
        try
        {
            var dirInfo = new DirectoryInfo(path);
            var attributes = dirInfo.Attributes;

            // Check for reparse point (junction/symbolic link)
            if ((attributes & System.IO.FileAttributes.ReparsePoint) == System.IO.FileAttributes.ReparsePoint)
            {
                return true;
            }
        }
        catch
        {
            // If we can't read attributes, assume it's not a junction
        }

        return false;
    }
}

