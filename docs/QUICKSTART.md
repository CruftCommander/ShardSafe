# ShardSafe Quick Start Guide

## Installation

### Prerequisites
- Windows 10 or 11
- .NET 8 Runtime
- Administrator privileges (for first run)

### Build from Source

```bash
# Clone repository
git clone <repository-url>
cd ShardSafe

# Build
dotnet build -c Release

# Run
dotnet run --project ShardSafe.csproj
```

## First Run

1. **Launch Application** (as Administrator):
   ```powershell
   Start-Process "ShardSafe.exe" -Verb RunAs
   ```

2. **Default Configuration Created**:
   - Location: `C:\ProgramData\ShardSafe\config.json`
   - Defaults applied automatically

3. **Edit Configuration**:
   Open `C:\ProgramData\ShardSafe\config.json` and set:
   ```json
   {
     "BackupTarget": "\\\\your-nas\\backups",
     "SourcePaths": ["C:\\Users\\YourName"]
   }
   ```

## Basic Configuration

### Minimum Required Settings

```json
{
  "BackupTarget": "\\\\server\\share\\backups",
  "SourcePaths": ["C:\\Users\\YourName\\Documents"]
}
```

### Common Configurations

#### Scenario 1: Personal Documents Only
```json
{
  "BackupTarget": "\\\\nas\\home\\backups",
  "HeadroomPercent": 15,
  "SourcePaths": [
    "C:\\Users\\YourName\\Documents",
    "C:\\Users\\YourName\\Desktop",
    "C:\\Users\\YourName\\Pictures"
  ],
  "ExcludeHidden": true,
  "ExcludeDefaultSystemData": true
}
```

#### Scenario 2: Project Files with Exclusions
```json
{
  "BackupTarget": "\\\\server\\projects\\backup",
  "SourcePaths": [
    "C:\\Projects",
    "C:\\src",
    "D:\\Code"
  ],
  "DefaultExclusions": {
    "Directories": [
      "bin", "obj", "node_modules", ".git", 
      "packages", ".vs", ".idea"
    ],
    "Extensions": [
      "*.tmp", "*.log", "*.cache"
    ]
  },
  "MaxFileSizeMB": 50
}
```

#### Scenario 3: Everything Except Large Files
```json
{
  "BackupTarget": "E:\\Backups",
  "SourcePaths": ["C:\\Users\\YourName"],
  "ExcludeHidden": true,
  "ExcludeDefaultSystemData": true,
  "MaxFileSizeMB": 100
}
```

## Running Backups

### Interactive Mode (Recommended)

```powershell
# As Administrator
Start-Process "ShardSafe.exe" -Verb RunAs
```

Application will:
1. Display backup destination
2. Show source paths
3. Enumerate files
4. Check space availability
5. Copy files with progress
6. Verify hashes
7. Generate summary report

### Scheduled Backups

Use Windows Task Scheduler:

```powershell
$action = New-ScheduledTaskAction -Execute "C:\Path\To\ShardSafe.exe"
$trigger = New-ScheduledTaskTrigger -Daily -At "2:00 AM"
Register-ScheduledTask -TaskName "ShardSafe Backup" -Action $action -Trigger $trigger
```

## Understanding Output

### Console Output

```
ShardSafe Backup Orchestrator starting
Version 1.0.0

Backup Destination: \\nas\backups
Source Paths: C:\Users\YourName

Starting ShardSafe backup operation
Estimated space required: 5,234,123 bytes (4.99 GB)
Space check passed: 100,000,000,000 bytes available
Starting copy phase
Copied file: C:\Users\YourName\Documents\file1.docx
Copied file: C:\Users\YourName\Documents\file2.pdf
...
Directory copy completed: 145 files copied, 0 skipped, 0 failed
Backup completed with exit code 0
```

### Log Files

**Location**: `%APPDATA%\ShardSafe\Logs\`

**Files**:
- `ShardSafe_YYYYMMDD.log` - Human readable
- `ShardSafe_YYYYMMDD.jsonl` - Machine readable

**View Latest**:
```powershell
Get-Content "$env:APPDATA\ShardSafe\Logs\ShardSafe_$(Get-Date -Format 'yyyyMMdd').log" -Tail 50
```

### Summary Report

Located at destination: `BackupSummary_YYYYMMDD_HHMMSS.txt`

## Exit Codes

- **0** - Success - All files backed up successfully
- **1** - Warnings - Some files skipped or warnings occurred
- **2** - Fatal Error - Backup failed completely

## Common Tasks

### Test Configuration Without Actually Copying

Currently not supported (see: dry-run mode planned).

Workaround: Point to a small test destination first.

### Exclude Specific File Types

Add to `DefaultExclusions.Extensions`:
```json
{
  "DefaultExclusions": {
    "Extensions": [
      "*.tmp", "*.log", "*.bak", 
      "*.zip"  // Add your exclusions here
    ]
  }
}
```

### Exclude Specific Directories

Add to `DefaultExclusions.Directories`:
```json
{
  "DefaultExclusions": {
    "Directories": [
      "bin", "obj", "node_modules",
      "LargeFiles"  // Add your directories here
    ]
  }
}
```

### Back Up Only Specific File Types

Use per-path filters:
```json
{
  "SourcePaths": ["C:\\Users\\YourName\\Downloads"],
  "PerPathFilters": {
    "C:\\Users\\YourName\\Downloads": {
      "Include": ["*.pdf", "*.docx"],
      "Exclude": ["*.exe"]
    }
  }
}
```

### Add Network Credentials

For NAS/UNC paths:
```powershell
# Method 1: Windows Credential Manager
cmdkey /add:your-nas-name /user:username /pass:password

# Method 2: Environment Variables
$env:SHARDSAFE_NAS_USER = "username"
$env:SHARDSAFE_NAS_PASS = "password"
```

## Quick Reference

### Configuration File Location
`C:\ProgramData\ShardSafe\config.json`

### Log Location
`%APPDATA%\ShardSafe\Logs\`

### Required Settings
- `BackupTarget` - Where to save backups
- `SourcePaths` - What to back up

### Important Settings
- `ExcludeHidden` - Skip hidden files (recommended: true)
- `ExcludeDefaultSystemData` - Skip AppData (recommended: true)
- `MaxFileSizeMB` - Skip large files (0 = unlimited)

### What Gets Excluded by Default
- Hidden files (`.git`, `.cursor`, etc.)
- AppData directories
- Junction points (Documents, My Pictures, etc.)
- Build artifacts (`bin`, `obj`, `node_modules`)
- Temporary files (`*.tmp`, `*.log`, etc.)
- Executables (`*.exe`, `*.dll`)
- IDE files (`*.suo`, `*.user`, etc.)

### What Gets Backed Up
- User documents
- Pictures and videos
- Projects and source code
- Desktop files
- Downloads (if not excluded)
- User-created databases (`.db`, `.sqlite`)

## Need Help?

1. Check [Troubleshooting](TROUBLESHOOTING.md) guide
2. Review logs in `%APPDATA%\ShardSafe\Logs\`
3. Enable debug logging for detailed information
4. Check [Configuration Reference](CONFIGURATION.md)

## Next Steps

- Read [Architecture Guide](ARCHITECTURE.md) to understand how it works
- Review [Filtering System](FILTERING.md) to customize what gets backed up
- Set up scheduled backups using Task Scheduler
- Test restore process periodically

