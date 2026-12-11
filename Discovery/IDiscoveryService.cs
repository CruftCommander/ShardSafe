namespace ShardSafe.Discovery;

/// <summary>
/// Discovers important paths on Windows (Known Folders, OneDrive, redirection).
/// </summary>
public interface IDiscoveryService
{
    /// <summary>
    /// Discover recommended source paths.
    /// </summary>
    Task<List<DiscoveredPath>> DiscoverPathsAsync();

    /// <summary>
    /// Detect if a path is a OneDrive location.
    /// </summary>
    bool IsOneDrivePath(string path);
}

/// <summary>
/// A discovered path with metadata.
/// </summary>
public class DiscoveredPath
{
    public string Path { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // "KnownFolder", "OneDrive", "Redirection", "Custom"
    public bool Recommended { get; set; }
}

