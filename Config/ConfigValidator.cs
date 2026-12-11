namespace ShardSafe.Config;

/// <summary>
/// Validates BackupConfiguration for semantic correctness.
/// </summary>
public static class ConfigValidator
{
    /// <summary>
    /// Validates configuration and returns list of validation errors.
    /// </summary>
    public static List<string> Validate(BackupConfiguration config)
    {
        var errors = new List<string>();

        // Validate HeadroomPercent
        if (config.HeadroomPercent < 0 || config.HeadroomPercent > 100)
        {
            errors.Add($"HeadroomPercent must be between 0 and 100, got {config.HeadroomPercent}");
        }

        // Validate BackupTarget
        if (string.IsNullOrWhiteSpace(config.BackupTarget))
        {
            errors.Add("BackupTarget is required");
        }
        else
        {
            // Basic path validation
            try
            {
                var path = Path.GetFullPath(config.BackupTarget);
            }
            catch (Exception ex)
            {
                errors.Add($"Invalid BackupTarget path: {ex.Message}");
            }
        }

        // Validate SourcePaths
        if (config.SourcePaths == null || config.SourcePaths.Count == 0)
        {
            errors.Add("At least one SourcePath is required");
        }
        else
        {
            foreach (var path in config.SourcePaths)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    errors.Add("SourcePaths cannot contain empty strings");
                    continue;
                }

                if (!Path.IsPathRooted(path))
                {
                    errors.Add($"SourcePath must be absolute: {path}");
                }
            }
        }

        // Validate Retry settings
        if (config.Retry.MaxRetries < 0)
        {
            errors.Add("Retry.MaxRetries cannot be negative");
        }

        if (config.Retry.BaseDelayMs < 0)
        {
            errors.Add("Retry.BaseDelayMs cannot be negative");
        }

        if (config.Retry.MaxDelayMs < config.Retry.BaseDelayMs)
        {
            errors.Add("Retry.MaxDelayMs must be >= Retry.BaseDelayMs");
        }

        // Validate Throttle settings
        if (config.Throttle.MaxConcurrentCopies < 1)
        {
            errors.Add("Throttle.MaxConcurrentCopies must be >= 1");
        }

        if (config.Throttle.MaxConcurrentHashes < 1)
        {
            errors.Add("Throttle.MaxConcurrentHashes must be >= 1");
        }

        return errors;
    }

    /// <summary>
    /// Validates and throws if invalid.
    /// </summary>
    public static void ValidateOrThrow(BackupConfiguration config)
    {
        var errors = Validate(config);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Configuration validation failed:\n{string.Join("\n", errors)}");
        }
    }
}

