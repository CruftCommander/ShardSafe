namespace ShardSafe.SpaceCheck;

/// <summary>
/// Checks free space on destination.
/// </summary>
public interface ISpaceChecker
{
    /// <summary>
    /// Get free bytes on destination.
    /// </summary>
    Task<long> GetFreeBytesAsync(string path);

    /// <summary>
    /// Get total bytes on destination.
    /// </summary>
    Task<long> GetTotalBytesAsync(string path);
}

/// <summary>
/// Result of space check.
/// </summary>
public class SpaceCheckResult
{
    public bool Sufficient { get; set; }
    public long RequiredBytes { get; set; }
    public long FreeBytes { get; set; }
    public int HeadroomPercent { get; set; }
    public long RequiredBytesWithHeadroom { get; set; }
}

