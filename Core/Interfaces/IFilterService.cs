namespace ShardSafe.Core.Interfaces;

/// <summary>
/// Defines filtering service for include/exclude/malicious patterns.
/// </summary>
public interface IFilterService
{
    /// <summary>
    /// Check if a file should be included based on all filters.
    /// </summary>
    bool ShouldInclude(string filePath, string? parentPath = null);
}

