namespace ShardSafe.Config;

/// <summary>
/// Root configuration model for ShardSafe backup operations.
/// </summary>
public class BackupConfiguration
{
    public const string DefaultConfigPath = @"C:\ProgramData\ShardSafe\config.json";
    
    /// <summary>Backup target path (UNC or local/USB)</summary>
    public string BackupTarget { get; set; } = string.Empty;

    /// <summary>Headroom percentage (0-100). Default: 15</summary>
    public int HeadroomPercent { get; set; } = 15;

    /// <summary>Verification mode: Inline or PostCopy. Default: Inline</summary>
    public VerificationMode VerificationMode { get; set; } = VerificationMode.Inline;

    /// <summary>Exclude hidden and dot-prefixed items. Default: true</summary>
    public bool ExcludeHidden { get; set; } = true;

    /// <summary>Exclude AppData, LocalAppData, ProgramData. Default: true</summary>
    public bool ExcludeDefaultSystemData { get; set; } = true;

    /// <summary>Exclude potentially malicious file types. Default: false</summary>
    public bool IgnoreMaliciousTypes { get; set; } = false;

    /// <summary>Maximum file size to copy in MB (0 = unlimited). Default: 0</summary>
    public int MaxFileSizeMB { get; set; } = 0;

    /// <summary>Source paths to include in backup</summary>
    public List<string> SourcePaths { get; set; } = new();

    /// <summary>Default exclusions for all paths</summary>
    public ExclusionSettings DefaultExclusions { get; set; } = new();

    /// <summary>Malicious file extensions to exclude when IgnoreMaliciousTypes=true</summary>
    public List<string> MaliciousExtensions { get; set; } = new()
    {
        "*.exe", "*.scr", "*.com", "*.bat", "*.cmd", "*.msi", "*.msp", "*.ps1", "*.psm1", "*.psd1",
        "*.vbs", "*.vbe", "*.js", "*.jse", "*.wsf", "*.wsh", "*.hta", "*.jar", "*.dll", "*.ocx",
        "*.sys", "*.drv", "*.reg", "*.gadget", "*.pif", "*.lnk", "*.chm", "*.sct", "*.inf",
        "*.iso", "*.img", "*.vhd", "*.vhdx", "*.7z", "*.zip", "*.rar", "*.ace", "*.cab",
        "*.pdf", "*.apk", "*.xap", "*.msix", "*.appx"
    };

    /// <summary>Per-path include/exclude filters</summary>
    public Dictionary<string, PerPathFilter> PerPathFilters { get; set; } = new();

    /// <summary>Create unique timestamped backup folders. Default: true</summary>
    public bool UniqueBackupFolders { get; set; } = true;

    /// <summary>Allow delta copy to existing folder. Default: true</summary>
    public bool AllowUpdateExisting { get; set; } = true;

    /// <summary>Retry policy configuration</summary>
    public RetrySettings Retry { get; set; } = new();

    /// <summary>Throttling configuration</summary>
    public ThrottleSettings Throttle { get; set; } = new();

    /// <summary>Logging configuration</summary>
    public LoggingSettings Logging { get; set; } = new();

    /// <summary>Credentials configuration</summary>
    public CredentialsSettings Credentials { get; set; } = new();

    /// <summary>Optional: Email notification settings</summary>
    public EmailSettings? NotificationsEmail { get; set; }

    /// <summary>Optional: Webhook notification settings</summary>
    public List<WebhookSettings> NotificationsWebhooks { get; set; } = new();
}

public enum VerificationMode
{
    Inline,
    PostCopy
}

public class ExclusionSettings
{
    /// <summary>Directory patterns to exclude (e.g., "bin", "obj", "node_modules")</summary>
    public List<string> Directories { get; set; } = new()
    {
        "bin", "obj", "node_modules", ".git", ".nuget", "Program Files", 
        "Program Files (x86)", "ProgramData"
    };

    /// <summary>File patterns to exclude (e.g., "*.tmp", "*.log")</summary>
    public List<string> Extensions { get; set; } = new()
    {
        // Original exclusions
        "*.tmp", "*.temp", "Thumbs.db", "*.old", "*.log", 
        "*.etl", "*.dmp", "*.~*", "*.gid", "*.dat", "*.exe", 
        "*.dll", "*.xml", "*.p7s", "*.part", "*.prp", "*.projectState", "*.gbf",
        
        // Build artifacts
        "*.obj", "*.o", "*.class", "*.pyc", "*.pyo", "*.pdb", "*.ilk",
        
        // IDE/Editor files
        "*.suo", "*.user", "*.sdf", "*.opensdf", "*.vspscc", "*.vssscc", "*.ipch",
        
        // Cache and temporary files
        "*.cache", "*.swp", "*.swo", "*.crdownload", "*.download", "*.!qb",
        
        // Database files (excluding *.db, *.sqlite, *.sqlite3 per user request)
        "*.ldb", "*.mdb", "*.accdb",
        
        // System files
        "*.DS_Store", "*.desktop", "*.lock", "*.lck",
        
        // Backup indicators (excluding *.bak per user request)
        "*_backup", "*_old", "*.orig",
        
        // Browser extensions
        "*.crx",
        
        // Media temp files
        "*.wmv.temp", "*.flv.temp",
        
        // Additional system/installer files
        "*.msi", "*.cab", "*.tga"
    };
}

public class PerPathFilter
{
    /// <summary>Include patterns for this path</summary>
    public List<string> Include { get; set; } = new();

    /// <summary>Exclude patterns for this path</summary>
    public List<string> Exclude { get; set; } = new();
}

public class RetrySettings
{
    /// <summary>Maximum retry attempts. Default: 3</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Base delay in milliseconds. Default: 500</summary>
    public int BaseDelayMs { get; set; } = 500;

    /// <summary>Maximum delay in milliseconds. Default: 30000</summary>
    public int MaxDelayMs { get; set; } = 30000;

    /// <summary>Use jitter in backoff. Default: true</summary>
    public bool UseJitter { get; set; } = true;
}

public class ThrottleSettings
{
    /// <summary>Maximum concurrent copy operations. Default: 4</summary>
    public int MaxConcurrentCopies { get; set; } = 4;

    /// <summary>Maximum concurrent hash operations. Default: 4</summary>
    public int MaxConcurrentHashes { get; set; } = 4;
}

public class LoggingSettings
{
    /// <summary>Copy logs to destination. Default: true</summary>
    public bool CopyToDestination { get; set; } = true;

    /// <summary>Log file rotation size in MB. Default: 50</summary>
    public int RotateSizeMB { get; set; } = 50;
}

public class CredentialsSettings
{
    /// <summary>Use Windows Credential Manager. Default: true</summary>
    public bool UseCredentialManager { get; set; } = true;

    /// <summary>Environment variable names for credentials</summary>
    public List<string> EnvironmentVariables { get; set; } = new()
    {
        "SHARDSAFE_NAS_USER", "SHARDSAFE_NAS_PASS"
    };
}

public class EmailSettings
{
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string PasswordSource { get; set; } = string.Empty; // e.g., "CredentialManager:ShardSafe_SMTP"
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string SubjectTemplate { get; set; } = "ShardSafe Backup: {Status}";
}

public class WebhookSettings
{
    public string Url { get; set; } = string.Empty;
    public List<string> OnEvents { get; set; } = new() { "Failure" };
    public bool SendFullReport { get; set; } = false;
}

