# ShardSafe Configuration Guide

## Configuration File Location

Default location: `C:\ProgramData\ShardSafe\config.json`

The application automatically creates a default configuration if the file doesn't exist.

## Configuration Properties

### Core Settings

#### BackupTarget
- **Type**: `string`
- **Required**: Yes
- **Default**: Empty (must be configured)
- **Description**: UNC path or local/USB drive path for backups
- **Example**: `"\\\\nas\\backups\\ShardSafe"` or `"E:\\Backups"`

#### SourcePaths
- **Type**: `List<string>`
- **Required**: Yes (at least one)
- **Default**: Empty list (populated automatically if empty)
- **Description**: List of directories to back up
- **Example**: `["C:\\Users\\YourName", "C:\\src"]`

#### HeadroomPercent
- **Type**: `int`
- **Required**: No
- **Default**: `15`
- **Range**: 0-100
- **Description**: Percentage of extra free space required beyond backup size
- **Note**: Ensures destination has breathing room for OS and other operations

#### VerificationMode
- **Type**: `enum` (`Inline` or `PostCopy`)
- **Required**: No
- **Default**: `Inline`
- **Description**: When to verify file hashes
  - `Inline`: Verify immediately after each file copy (default, recommended)
  - `PostCopy`: Verify all files after copy completes (faster but less safe)

#### ExcludeHidden
- **Type**: `bool`
- **Required**: No
- **Default**: `true`
- **Description**: Skip hidden files and dot-prefix directories
- **Effect**: Excludes `.cursor`, `.git`, `.vs`, etc.

#### ExcludeDefaultSystemData
- **Type**: `bool`
- **Required**: No
- **Default**: `true`
- **Description**: Skip Windows system data directories
- **Effect**: Excludes `AppData`, `LocalAppData`, `ProgramData`

#### IgnoreMaliciousTypes
- **Type**: `bool`
- **Required**: No
- **Default**: `false`
- **Description**: Enable additional filtering for potentially dangerous files
- **Effect**: Excludes `.exe`, `.bat`, `.cmd`, `.vbs`, `.js`, etc. when enabled

#### MaxFileSizeMB
- **Type**: `int`
- **Required**: No
- **Default**: `0` (unlimited)
- **Description**: Maximum file size to copy in megabytes
- **Example**: `125` = Skip files larger than 125 MB

### Exclusion Settings

#### DefaultExclusions

##### Directories
- **Type**: `List<string>`
- **Default**: `["bin", "obj", "node_modules", ".git", ".nuget", "Program Files", "Program Files (x86)", "ProgramData"]`
- **Description**: Directory names to exclude
- **Match**: Contains check (case-insensitive)

##### Extensions
- **Type**: `List<string>`
- **Default**: See [Complete List](#complete-file-exclusions)
- **Description**: File extensions to exclude
- **Match**: Glob pattern matching

### Copy Settings

#### UniqueBackupFolders
- **Type**: `bool`
- **Default**: `true`
- **Description**: Create timestamped backup folders
- **Example**: `Backups_20231028_153045`

#### AllowUpdateExisting
- **Type**: `bool`
- **Default**: `true`
- **Description**: Allow updating files in existing backup folders

### Retry Settings

#### MaxRetries
- **Type**: `int`
- **Default**: `3`
- **Description**: Maximum retry attempts for failed operations

#### BaseDelayMs
- **Type**: `int`
- **Default**: `500`
- **Description**: Initial delay between retries in milliseconds

#### MaxDelayMs
- **Type**: `int`
- **Default**: `30000`
- **Description**: Maximum delay between retries in milliseconds

#### UseJitter
- **Type**: `bool`
- **Default**: `true`
- **Description**: Add random jitter to retry delays to prevent thundering herd

### Throttle Settings

#### MaxConcurrentCopies
- **Type**: `int`
- **Default**: `4`
- **Minimum**: `1`
- **Description**: Maximum concurrent file copy operations (future use)

#### MaxConcurrentHashes
- **Type**: `int`
- **Default**: `4`
- **Minimum**: `1`
- **Description**: Maximum concurrent hash calculations (future use)

### Logging Settings

#### CopyToDestination
- **Type**: `bool`
- **Default**: `true`
- **Description**: Copy log files to backup destination

#### RotateSizeMB
- **Type**: `int`
- **Default**: `50`
- **Description**: Log file rotation size in megabytes

### Credentials Settings

#### UseCredentialManager
- **Type**: `bool`
- **Default**: `true`
- **Description**: Use Windows Credential Manager for credentials

#### EnvironmentVariables
- **Type**: `List<string>`
- **Default**: `["SHARDSAFE_NAS_USER", "SHARDSAFE_NAS_PASS"]`
- **Description**: Environment variable names for credentials

## Complete File Exclusions

### Original Exclusions
- `*.tmp`, `*.temp` - Temporary files
- `Thumbs.db` - Thumbnail database
- `*.old`, `*.log` - Old files and logs
- `*.etl`, `*.dmp` - Event trace logs and dumps
- `*.~*`, `*.gid` - Temporary copies
- `*.dat` - Data files

### Executables
- `*.exe` - Executables
- `*.dll` - Dynamic link libraries

### Office/XML
- `*.xml` - XML files
- `*.p7s` - Digital signatures

### IDE/Project Files
- `*.part`, `*.prp`, `*.projectState`, `*.gbf` - IDE project state

### Build Artifacts
- `*.obj`, `*.o` - Object files
- `*.class` - Java bytecode
- `*.pyc`, `*.pyo` - Python bytecode
- `*.pdb`, `*.ilk` - Debug symbols

### IDE Configuration
- `*.suo`, `*.user` - Visual Studio user settings
- `*.sdf`, `*.opensdf` - IDE databases
- `*.vspscc`, `*.vssscc` - Source control files
- `*.ipch` - Precompiled headers

### Cache/Temporary
- `*.cache` - Cache files
- `*.swp`, `*.swo` - Editor swap files
- `*.crdownload` - Chrome downloads
- `*.download` - Downloads
- `*.!qb` - Temporary download files

### Database (Selected)
- `*.ldb` - Database locks
- `*.mdb` - Microsoft Access
- `*.accdb` - Access databases

**Note**: The following database files are **NOT** excluded (preserved):
- `*.bak`, `*.vmdk`, `*.vdi`, `*.qcow2`, `*.db`, `*.sqlite`, `*.sqlite3`, `*.dmg`

### System Files
- `*.DS_Store` - macOS metadata
- `*.desktop` - Linux desktop entries
- `*.lock`, `*.lck` - Lock files

### Backup Indicators
- `*_backup`, `*_old` - Backup files
- `*.orig` - Original backups

### Browser
- `*.crx` - Chrome extensions

### Media Temporary
- `*.wmv.temp`, `*.flv.temp` - Partial video files

## Example Configuration

```json
{
  "BackupTarget": "\\\\nas\\backups\\ShardSafe",
  "HeadroomPercent": 15,
  "VerificationMode": "Inline",
  "ExcludeHidden": true,
  "ExcludeDefaultSystemData": true,
  "IgnoreMaliciousTypes": false,
  "MaxFileSizeMB": 0,
  "SourcePaths": [
    "C:\\Users\\YourName\\Documents",
    "C:\\Users\\YourName\\Projects",
    "C:\\src"
  ],
  "DefaultExclusions": {
    "Directories": [
      "bin", "obj", "node_modules", ".git", ".nuget"
    ],
    "Extensions": [
      "*.tmp", "*.log", "*.bak"
    ]
  },
  "UniqueBackupFolders": true,
  "AllowUpdateExisting": true,
  "Retry": {
    "MaxRetries": 3,
    "BaseDelayMs": 500,
    "MaxDelayMs": 30000,
    "UseJitter": true
  },
  "Throttle": {
    "MaxConcurrentCopies": 4,
    "MaxConcurrentHashes": 4
  },
  "Logging": {
    "CopyToDestination": true,
    "RotateSizeMB": 50
  },
  "Credentials": {
    "UseCredentialManager": true,
    "EnvironmentVariables": [
      "SHARDSAFE_NAS_USER",
      "SHARDSAFE_NAS_PASS"
    ]
  }
}
```

## Validation Rules

### Required Fields
- `BackupTarget`: Must not be empty
- `SourcePaths`: Must contain at least one path

### Validation Checks
- `HeadroomPercent`: Must be between 0 and 100
- `Retry.MaxRetries`: Must be ≥ 0
- `Retry.BaseDelayMs`: Must be ≥ 0
- `Retry.MaxDelayMs`: Must be ≥ `BaseDelayMs`
- `Throttle.MaxConcurrentCopies`: Must be ≥ 1
- `Throttle.MaxConcurrentHashes`: Must be ≥ 1

### Path Requirements
- `SourcePaths`: Must be absolute paths
- `BackupTarget`: Can be UNC or local path

## Automatic Configuration Creation

If `config.json` doesn't exist, ShardSafe will:
1. Create directory `C:\ProgramData\ShardSafe` if needed
2. Generate default configuration with sensible defaults
3. Leave `BackupTarget` empty, so you must set it to your NAS share or removable drive
4. Set `SourcePaths` to current user profile
5. Log the configuration location
6. Prompt user to set BackupTarget and review SourcePaths before running backups

## Per-Path Filtering

Advanced filtering allows different inclusion/exclusion rules per source path:

```json
"PerPathFilters": {
  "C:\\Users\\YourName\\Downloads": {
    "Include": ["*.docx", "*.pdf", "*.txt"],
    "Exclude": ["*.exe", "*.msi"]
  },
  "C:\\Users\\YourName\\Documents\\Photos": {
    "Include": ["*.jpg", "*.png", "*.raw"],
    "Exclude": ["Thumbs.db"]
  }
}
```

**Filter Chain**:
1. Include patterns applied first (if defined)
2. Exclude patterns applied second
3. Default exclusions always apply

## Credential Management

### Windows Credential Manager
Stores credentials securely in Windows vault.

**Add Credentials**:
```powershell
cmdkey /add:nas.target.com /user:username /pass:password
```

### Environment Variables
Alternative credential source.

**Set Environment Variables**:
```powershell
$env:SHARDSAFE_NAS_USER = "username"
$env:SHARDSAFE_NAS_PASS = "password"
```

## Advanced Configuration

### Network Timeout
Configure via `appsettings.json`:
```json
{
  "NetworkTimeout": 30000
}
```

### Logging Levels
Control via Serilog configuration in `LoggingExtensions.cs`.

Available levels:
- `Verbose`
- `Debug`
- `Information`
- `Warning`
- `Error`
- `Fatal`

