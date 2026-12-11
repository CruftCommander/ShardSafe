namespace ShardSafe.CopyEngine;

/// <summary>
/// Unified copy engine interface.
/// </summary>
public interface ICopyEngine
{
    /// <summary>
    /// Copy file from source to destination.
    /// </summary>
    Task<bool> CopyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copy directory tree from source to destination.
    /// </summary>
    Task<CopyResult> CopyDirectoryAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of copy operation.
/// </summary>
public class CopyResult
{
    public int FilesCopied { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }
    public List<string> Errors { get; set; } = new();
}

