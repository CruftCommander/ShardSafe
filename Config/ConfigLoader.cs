using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace ShardSafe.Config;

/// <summary>
/// Loads and merges BackupConfiguration from JSON file with defaults and overrides.
/// </summary>
public static class ConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        WriteIndented = true
    };

    /// <summary>
    /// Load configuration from file, merging with defaults.
    /// </summary>
    public static BackupConfiguration LoadFromFile(string configPath, ILogger? logger = null)
    {
        BackupConfiguration config;

        if (File.Exists(configPath))
        {
            logger?.LogInformation("Loading configuration from {ConfigPath}", configPath);
            var json = File.ReadAllText(configPath);
            config = JsonSerializer.Deserialize<BackupConfiguration>(json, JsonOptions) 
                ?? throw new InvalidOperationException("Failed to deserialize configuration");
        }
        else
        {
            logger?.LogWarning("Config file not found at {ConfigPath}, creating default configuration", configPath);
            config = CreateDefault();
            SaveToFile(config, configPath, logger);
            logger?.LogInformation("Default configuration created at {ConfigPath}. Please set BackupTarget and review SourcePaths before running backups.", configPath);
        }

        // Validate
        var errors = ConfigValidator.Validate(config);
        if (errors.Count > 0)
        {
            var errorMessage = string.Join("; ", errors);
            logger?.LogError("Configuration validation failed: {Errors}", errorMessage);
            
            // Provide helpful guidance for common issues
            var helpfulMessage = errorMessage;
            if (errors.Any(e => e.Contains("SourcePath")))
            {
                helpfulMessage += "\n\nTo fix: Open " + configPath + " and add at least one SourcePath entry.";
                helpfulMessage += "\nExample: \"SourcePaths\": [\"C:\\\\Users\\\\YourName\"]";
            }
            if (errors.Any(e => e.Contains("BackupTarget is required")))
            {
                helpfulMessage += "\n\nTo fix: Open " + configPath + " and set BackupTarget to a NAS share or removable drive.";
                helpfulMessage += "\nExample: \"BackupTarget\": \"\\\\\\\\nas\\\\backups\\\\ShardSafe\"";
            }
            
            throw new InvalidOperationException($"Configuration validation failed: {helpfulMessage}");
        }

        return config;
    }

    /// <summary>
    /// Save configuration to file.
    /// </summary>
    public static void SaveToFile(BackupConfiguration config, string configPath, ILogger? logger = null)
    {
        logger?.LogInformation("Saving configuration to {ConfigPath}", configPath);
        
        var directory = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(configPath, json);
    }

    /// <summary>
    /// Create a default configuration with sensible defaults.
    /// </summary>
    public static BackupConfiguration CreateDefault()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        return new BackupConfiguration
        {
            // No default destination: the user sets BackupTarget to a NAS share or removable drive.
            BackupTarget = string.Empty,
            HeadroomPercent = 15,
            VerificationMode = VerificationMode.Inline,
            ExcludeHidden = true,
            ExcludeDefaultSystemData = true,
            IgnoreMaliciousTypes = false,
            UniqueBackupFolders = true,
            AllowUpdateExisting = true,
            SourcePaths = new List<string> { userProfile },
            DefaultExclusions = new ExclusionSettings(),
            MaliciousExtensions = new List<string>
            {
                "*.exe", "*.scr", "*.com", "*.bat", "*.cmd", "*.msi", "*.msp", "*.ps1", "*.psm1",
                "*.psd1", "*.vbs", "*.vbe", "*.js", "*.jse", "*.wsf", "*.wsh", "*.hta", "*.jar",
                "*.dll", "*.ocx", "*.sys", "*.drv", "*.reg", "*.gadget", "*.pif", "*.lnk", "*.chm",
                "*.sct", "*.inf", "*.iso", "*.img", "*.vhd", "*.vhdx", "*.7z", "*.zip", "*.rar",
                "*.ace", "*.cab", "*.pdf", "*.apk", "*.xap", "*.msix", "*.appx"
            },
            PerPathFilters = new Dictionary<string, PerPathFilter>(),
            Retry = new RetrySettings
            {
                MaxRetries = 3,
                BaseDelayMs = 500,
                MaxDelayMs = 30000,
                UseJitter = true
            },
            Throttle = new ThrottleSettings
            {
                MaxConcurrentCopies = 4,
                MaxConcurrentHashes = 4
            },
            Logging = new LoggingSettings
            {
                CopyToDestination = true,
                RotateSizeMB = 50
            },
            Credentials = new CredentialsSettings
            {
                UseCredentialManager = true,
                EnvironmentVariables = new List<string> { "SHARDSAFE_NAS_USER", "SHARDSAFE_NAS_PASS" }
            }
        };
    }
}

