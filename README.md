# ShardSafe

**ShardSafe** is a Windows 10/11–focused, C# .NET backup orchestrator that safely copies user and project data to NAS (UNC) or USB/removable destinations with robust filtering, inline cryptographic verification, and comprehensive space checks.

## Features

- **Multiple Target Types**: Back up to NAS (UNC) or USB/removable drives
- **Intelligent Filtering**: Include/exclude patterns per directory, exclude hidden/system data by default
- **Space Awareness**: Pre-copy space estimation with configurable headroom
- **Smart Copy Engine**: .NET copy engine with filtering, junction detection, and safety features
- **Cryptographic Verification**: Inline SHA-256 verification by default
- **Junction Point Detection**: Automatically skips Windows junction points (Documents, AppData, etc.) to prevent access denied errors
- **AppData Exclusion**: Automatically excludes `%APPDATA%` directories (cache, temp, app settings)
- **.NET Copy Engine**: Pure C# implementation with advanced filtering and safety features
- **Retry & Backoff**: Automatic retry with exponential backoff for transient errors
- **Structured Logging**: Dual logging (human-readable + JSON) with Serilog

### About Junction Points

Junction points are Windows shortcuts at the directory level that redirect to another location. They're often used by Windows and applications to maintain compatibility or redirect data:

- **Documents** → Often redirects to OneDrive or network location
- **My Pictures/My Videos** → Redirects to actual folder location
- **AppData\Roaming** → May redirect to network location
- **Application Data** → Legacy redirect for older applications

ShardSafe detects and skips these automatically because:
1. They can cause "access denied" errors
2. They may point to network locations you don't control
3. They're not actual data—just pointers
4. Backing them up would duplicate or fail

### Why Exclude AppData?

The `%APPDATA%` directory (Local, Roaming, LocalLow) contains:
- **Cache files** - Temporary data that can be regenerated
- **Application settings** - User-specific preferences and state
- **Browser data** - History, temp files, cache
- **Large databases** - Email PST files, chat history
- **Application storage** - Database files, temp data

**ShardSafe excludes AppData because**:
- These files are often massive (GBs of browser cache)
- They're application-specific and should be managed by each app
- They can be regenerated or cause compatibility issues if restored
- Most users want to backup their *documents*, not their *application state*

**What ShardSafe DOES back up** (outside AppData):
- Documents, Pictures, Videos, Desktop files
- Projects and source code (outside AppData)
- User-created databases (`.db`, `.sqlite` files in user folders)
- Downloads, user files
- Any file YOU created in your user directory

## Requirements

- Windows 10 or Windows 11
- .NET 8 Runtime
- Robocopy (optional; falls back to .NET copy engine if missing)

## Quick Start

### 1. Build

```bash
dotnet build -c Release
```

### 2. Create Configuration

Create a configuration file at `%ProgramData%\ShardSafe\config.json`:

```json
{
  "BackupTarget": "\\\\nas\\backups\\ShardSafe",
  "HeadroomPercent": 15,
  "VerificationMode": "Inline",
  "ExcludeHidden": true,
  "ExcludeDefaultSystemData": true,
  "IgnoreMaliciousTypes": false,
  "SourcePaths": ["C:\\Users\\YourName"],
  "DefaultExclusions": {
    "Directories": ["bin", "obj", "node_modules", ".git"],
    "Extensions": ["*.tmp", "*.log", "*.bak"]
  },
  "Retry": {
    "MaxRetries": 3,
    "BaseDelayMs": 500,
    "MaxDelayMs": 30000,
    "UseJitter": true
  },
  "Throttle": {
    "MaxConcurrentCopies": 4,
    "MaxConcurrentHashes": 4
  }
}
```

### 3. Run

```bash
dotnet run --project ShardSafe.csproj
```

Or execute the compiled binary:

```bash
ShardSafe.exe
```

## Exit Codes

- `0` - Success
- `1` - Success with warnings (skipped files, non-fatal errors)
- `2` - Fatal error (dependencies missing, insufficient space, target unreachable)

## Configuration

### Source Paths

Configure which directories to back up in `SourcePaths`:

```json
"SourcePaths": ["C:\\Users\\YourName", "C:\\src", "D:\\Projects"]
```

### Filters

Per-path filtering (include before exclude):

```json
"PerPathFilters": {
  "C:\\Users\\YourName\\Downloads": {
    "Include": ["*.docx", "*.pdf", "*.txt"],
    "Exclude": ["*.exe", "*.msi"]
  }
}
```

### Headroom

Enforce free space headroom before backup:

```json
"HeadroomPercent": 15
```

Requires free space ≥ required × (1 + 15%).

## Architecture

ShardSafe is organized into namespaces:

- **ShardSafe.Core** - Retry policy, hashing, filtering, path enumeration
- **ShardSafe.Discovery** - Known Folders, OneDrive, folder redirection detection
- **ShardSafe.SpaceCheck** - Space estimation (robocopy /L) and checking (UNC P/Invoke)
- **ShardSafe.CopyEngine** - Robocopy adapter + .NET fallback
- **ShardSafe.Verification** - SHA-256 hash verification
- **ShardSafe.Orchestration** - Backup lifecycle orchestration
- **ShardSafe.Credentials** - Credential Manager and environment variable providers

## Logging

Logs are written to:
- Console (human-readable)
- `%AppData%\ShardSafe\Logs\ShardSafe_*.log` (human-readable)
- `%AppData%\ShardSafe\Logs\ShardSafe_*.jsonl` (structured JSON)

Each backup also generates a summary report at the destination:
`BackupSummary_yyyyMMdd_HHmmss.txt`

## Documentation

Comprehensive documentation is available in the `docs/` directory:

- **[Quick Start Guide](docs/QUICKSTART.md)** - Get started in 5 minutes
- **[Architecture Guide](docs/ARCHITECTURE.md)** - System architecture and component design
- **[Configuration Guide](docs/CONFIGURATION.md)** - Detailed configuration reference
- **[Filtering System](docs/FILTERING.md)** - How file filtering works
- **[Troubleshooting](docs/TROUBLESHOOTING.md)** - Common issues and solutions

## License

See [LICENSE.txt](LICENSE.txt)
