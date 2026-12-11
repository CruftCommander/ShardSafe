namespace ShardSafe.SpaceCheck;

/// <summary>
/// Estimates required space for backup.
/// </summary>
public interface ISpaceEstimator
{
    /// <summary>
    /// Estimate required bytes for backup.
    /// </summary>
    Task<EstimateResult> EstimateAsync(List<string> sourcePaths, string? existingDestinationPath = null);
    
    /// <summary>
    /// Gets all file paths for statistics analysis.
    /// </summary>
    Task<List<string>> GetAllFilesForStatsAsync(List<string> sourcePaths, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of space estimation.
/// </summary>
public class EstimateResult
{
    public long TotalBytes { get; set; }
    public int FileCount { get; set; }
    public string Method { get; set; } = string.Empty; // "Robocopy" or "Enumerator"
}

