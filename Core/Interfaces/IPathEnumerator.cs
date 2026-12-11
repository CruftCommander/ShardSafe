namespace ShardSafe.Core.Interfaces;

/// <summary>
/// Enumerates files from source paths with reparse-point safety.
/// </summary>
public interface IPathEnumerator
{
    /// <summary>
    /// Enumerate files from all source paths.
    /// </summary>
    Task<List<FileInfo>> EnumerateFilesAsync(List<string> sourcePaths, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enumerate files from a single path.
    /// </summary>
    Task<List<FileInfo>> EnumerateFilesAsync(string sourcePath, CancellationToken cancellationToken = default);
}

/// <summary>
/// File info result.
/// </summary>
public class FileInfo
{
    public string FullPath { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime LastWriteTime { get; set; }
    public DateTime CreationTime { get; set; }
}

