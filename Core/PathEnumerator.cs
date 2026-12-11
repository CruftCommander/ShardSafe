using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ShardSafe.Core.Interfaces;
using FileInfo = ShardSafe.Core.Interfaces.FileInfo;

namespace ShardSafe.Core;

/// <summary>
/// Enumerates files with reparse-point loop detection.
/// </summary>
public class PathEnumerator : IPathEnumerator
{
    private readonly ILogger<PathEnumerator> _logger;
    private readonly HashSet<string> _visitedPaths = new(StringComparer.OrdinalIgnoreCase);

    public PathEnumerator(ILogger<PathEnumerator> logger)
    {
        _logger = logger;
    }

    public Task<List<FileInfo>> EnumerateFilesAsync(List<string> sourcePaths, CancellationToken cancellationToken = default)
    {
        var allFiles = new ConcurrentBag<FileInfo>();

        Parallel.ForEach(sourcePaths, new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = Environment.ProcessorCount
        }, sourcePath =>
        {
            try
            {
                var files = EnumerateFilesAsync(sourcePath, cancellationToken).Result;
                foreach (var file in files)
                {
                    allFiles.Add(file);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enumerating files from {SourcePath}", sourcePath);
            }
        });

        return Task.FromResult(allFiles.ToList());
    }

    public async Task<List<FileInfo>> EnumerateFilesAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        _visitedPaths.Clear();
        var files = new List<FileInfo>();

        await Task.Run(() =>
        {
            EnumerateDirectory(sourcePath, files, cancellationToken);
        }, cancellationToken);

        _logger.LogDebug("Enumerated {FileCount} files from {SourcePath}", files.Count, sourcePath);
        return files;
    }

    private void EnumerateDirectory(string directory, List<FileInfo> files, CancellationToken cancellationToken)
    {
        try
        {
            // Check for reparse-point loops
            var normalizedPath = Path.GetFullPath(directory);
            if (_visitedPaths.Contains(normalizedPath))
            {
                _logger.LogWarning("Detected reparse-point loop at {Directory}", directory);
                return;
            }

            _visitedPaths.Add(normalizedPath);

            // Enumerate files
            var filePaths = Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly);
            foreach (var filePath in filePaths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                files.Add(CreateFileInfo(filePath));
            }

            // Enumerate subdirectories
            var subDirs = Directory.GetDirectories(directory, "*", SearchOption.TopDirectoryOnly);
            foreach (var subDir in subDirs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                // Skip junction points
                if (IsJunctionPoint(subDir))
                {
                    _logger.LogTrace("Skipping junction point: {SubDir}", subDir);
                    continue;
                }
                
                // Skip AppData directories entirely
                if (IsAppDataDirectory(subDir))
                {
                    _logger.LogTrace("Skipping AppData directory: {SubDir}", subDir);
                    continue;
                }
                
                try
                {
                    EnumerateDirectory(subDir, files, cancellationToken);
                }
                catch (UnauthorizedAccessException)
                {
                    _logger.LogWarning("Access denied to {Directory}", subDir);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error accessing subdirectory {Directory}", subDir);
                }
            }

            // Remove from visited on exit (for cleanup, though HashSet doesn't maintain stack)
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Access denied to {Directory}", directory);
        }
        catch (DirectoryNotFoundException)
        {
            _logger.LogWarning("Directory not found: {Directory}", directory);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enumerating directory {Directory}", directory);
        }
    }

    private static FileInfo CreateFileInfo(string filePath)
    {
        try
        {
            var fi = new System.IO.FileInfo(filePath);
            return new ShardSafe.Core.Interfaces.FileInfo
            {
                FullPath = filePath,
                Size = fi.Exists ? fi.Length : 0,
                LastWriteTime = fi.Exists ? fi.LastWriteTimeUtc : DateTime.MinValue,
                CreationTime = fi.Exists ? fi.CreationTimeUtc : DateTime.MinValue
            };
        }
        catch
        {
            return new ShardSafe.Core.Interfaces.FileInfo
            {
                FullPath = filePath,
                Size = 0,
                LastWriteTime = DateTime.MinValue,
                CreationTime = DateTime.MinValue
            };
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

    private bool IsAppDataDirectory(string path)
    {
        try
        {
            // Get the local AppData directory for current user
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            
            // Check if path is inside AppData (Local, Roaming, or LocalLow)
            var normalizedPath = Path.GetFullPath(path);
            var normalizedLocalAppData = Path.GetFullPath(localAppData);
            var normalizedAppData = Path.GetFullPath(appData);
            
            // Get parent of AppData to catch all AppData subdirectories
            var appDataParent = Path.GetDirectoryName(normalizedAppData) ?? string.Empty;
            
            if (normalizedPath.StartsWith(normalizedLocalAppData, StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.StartsWith(normalizedAppData, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            
            // Also check for AppData in the path structure
            if (normalizedPath.Contains("\\AppData\\", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        catch
        {
            // If we can't check, assume it's not AppData
        }

        return false;
    }
}

