namespace ShardSafe.Config;

/// <summary>
/// Merges configuration overrides from CLI arguments into base configuration.
/// </summary>
public static class ConfigMerger
{
    public static BackupConfiguration Merge(BackupConfiguration baseConfig, ConfigOverrides overrides)
    {
        // Apply overrides
        if (!string.IsNullOrEmpty(overrides.BackupTarget))
        {
            baseConfig.BackupTarget = overrides.BackupTarget;
        }

        if (overrides.HeadroomPercent.HasValue)
        {
            baseConfig.HeadroomPercent = overrides.HeadroomPercent.Value;
        }

        if (overrides.VerificationMode.HasValue)
        {
            baseConfig.VerificationMode = overrides.VerificationMode.Value;
        }

        if (overrides.IgnoreMaliciousTypes.HasValue)
        {
            baseConfig.IgnoreMaliciousTypes = overrides.IgnoreMaliciousTypes.Value;
        }

        if (overrides.SourcePaths != null && overrides.SourcePaths.Count > 0)
        {
            baseConfig.SourcePaths = overrides.SourcePaths;
        }

        if (overrides.MaxConcurrentCopies.HasValue)
        {
            baseConfig.Throttle.MaxConcurrentCopies = overrides.MaxConcurrentCopies.Value;
        }

        if (overrides.MaxConcurrentHashes.HasValue)
        {
            baseConfig.Throttle.MaxConcurrentHashes = overrides.MaxConcurrentHashes.Value;
        }

        return baseConfig;
    }
}

/// <summary>
/// Configuration overrides from CLI arguments.
/// </summary>
public class ConfigOverrides
{
    public string? BackupTarget { get; set; }
    public int? HeadroomPercent { get; set; }
    public VerificationMode? VerificationMode { get; set; }
    public bool? IgnoreMaliciousTypes { get; set; }
    public List<string>? SourcePaths { get; set; }
    public int? MaxConcurrentCopies { get; set; }
    public int? MaxConcurrentHashes { get; set; }
}

