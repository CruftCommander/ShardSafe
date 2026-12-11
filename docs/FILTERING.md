# ShardSafe Filtering System

## Overview

ShardSafe uses a multi-stage filtering system to intelligently exclude unnecessary files from backups while preserving important user data.

## Filter Architecture

```
┌─────────────────────────────────────────┐
│          File to Process                 │
└──────────────┬──────────────────────────┘
                │
                ▼
    ┌───────────────────────┐
    │ Hidden File Check      │
    │ (if ExcludeHidden)     │
    └─────────┬──────────────┘
              │
         ┌────┴────┐
         │   Yes   │ ───────────┐
         └────┬────┘            │
              │                 │
              No                │
              ▼                 │
    ┌───────────────────────┐   │
    │ System Data Check     │   │
    │ (if ExcludeDefaultSystemData)│
    └─────────┬──────────────┘   │
              │                  │
         ┌────┴────┐             │
         │   Yes   │ ────────────┤
         └────┬────┘             │
              │                  │
              No                 │
              ▼                  │
    ┌───────────────────────┐   │
    │ Per-Path Include Check│   │
    └─────────┬──────────────┘   │
              │                  │
         ┌────┴────┐             │
         │  No Match │────────────┤
         └────┬────┘             │
              │                  │
            Match                │
              ▼                  │
    ┌───────────────────────┐   │
    │ Extension Exclusions   │   │
    └─────────┬──────────────┘   │
              │                  │
         ┌────┴────┐             │
         │  Match   │────────────┤
         └────┬────┘             │
              │                  │
            No Match             │
              ▼                  │
    ┌───────────────────────┐   │
    │ Directory Exclusions   │   │
    └─────────┬──────────────┘   │
              │                  │
         ┌────┴────┐             │
         │  Match   │────────────┤
         └────┬────┘             │
              │                  │
            No Match             │
              ▼                  │
    ┌───────────────────────┐   │
    │ Malicious Type Check   │   │
    │ (if IgnoreMaliciousTypes)│
    └─────────┬──────────────┘   │
              │                  │
         ┌────┴────┐             │
         │  Match   │────────────┤
         └────┬────┘             │
              │                  │
            No Match             │
              ▼                  │
         ✅ INCLUDE FILE          │
              │                  │
              ▼                  │
    ┌───────────────────────┐    │
    │ Max File Size Check   │    │
    └─────────┬──────────────┘    │
              │                   │
         ┌────┴────┐              │
         │ Too Large│─────────────┘
         └────┬────┘
              │
            OK
              ▼
    ┌───────────────────┐
    │  COPY FILE        │
    └───────────────────┘
```

## Filtering Stages

### Stage 1: Hidden Files

**Condition**: `ExcludeHidden = true` (default)

**What's Excluded**:
- Files with `.` prefix (e.g., `.cursor`, `.gitconfig`)
- Files with `Hidden` file attribute
- Directories with `.` prefix (e.g., `.git`, `.vs`, `.cursor`)

**Rationale**: Hidden files are typically configuration or temporary files that can be regenerated.

**Example Excluded Files**:
```
.gitconfig
.cursor
.bash_history
.vscode/settings.json
.git/HEAD
```

### Stage 2: System Data Directories

**Condition**: `ExcludeDefaultSystemData = true` (default)

**What's Excluded**:
- `%APPDATA%` (Roaming AppData)
- `%LOCALAPPDATA%` (Local AppData)
- `C:\Users\{username}\AppData\*`
- `ProgramData` (system-wide)

**Rationale**: AppData contains application state that should be managed by each application, not backed up.

**Junction Point Detection**:
Automatically skips Windows junction points that often point to AppData locations.

### Stage 3: Per-Path Include Patterns

**Condition**: `PerPathFilters` configuration exists for this path

**How It Works**:
1. Check if file path starts with any configured per-path filter key
2. If match found, apply include patterns first
3. If include patterns exist and file doesn't match, exclude
4. Then apply exclude patterns
5. If file matches exclude pattern, exclude

**Example**:
```json
"PerPathFilters": {
  "C:\\Users\\YourName\\Downloads": {
    "Include": ["*.pdf", "*.docx"],
    "Exclude": ["*.exe"]
  }
}
```

**Behavior**:
- `document.pdf` → Included (matches include)
- `spreadsheet.xlsx` → Excluded (doesn't match include)
- `install.exe` → Excluded (matches exclude)

### Stage 4: File Extension Exclusions

**Condition**: Always applies

**Default Exclusions**:
- Temporary files: `*.tmp`, `*.temp`, `*.old`
- Logs: `*.log`, `*.etl`, `*.dmp`
- Build artifacts: `*.obj`, `*.pdb`, `*.pyc`
- IDE files: `*.suo`, `*.user`, `*.sdf`
- Cache files: `*.cache`, `*.swp`, `*.crdownload`
- System files: `*.DS_Store`, `*.desktop`

**See Complete List**: [docs/CONFIGURATION.md](./CONFIGURATION.md#complete-file-exclusions)

**Matching Logic**:
```csharp
// Glob pattern matching
"*.log" → matches "file.log", "important.log"
"*.~*" → matches "file.~123", "backup.~tmp"
"*_backup" → matches "data_backup", "file_backup.txt"
```

### Stage 5: Directory Name Exclusions

**Condition**: Always applies

**Default Exclusions**:
- Build directories: `bin`, `obj`, `node_modules`
- Version control: `.git`, `.svn`, `.hg`
- IDE directories: `.vs`, `.idea`, `.vscode`
- Package managers: `.nuget`, `packages`
- System directories: `Program Files`, `ProgramData`

**Matching Logic**:
```csharp
// Contains match (case-insensitive)
"\\bin\\" → "C:\\project\\bin\\debug.exe" ✅
"\\obj\\" → "C:\\src\\obj\\Debug\\app.dll" ✅
```

### Stage 6: Malicious File Types

**Condition**: `IgnoreMaliciousTypes = true`

**What's Excluded**:
- Scripts: `*.bat`, `*.cmd`, `*.ps1`, `*.vbs`, `*.js`
- Executables: `*.exe`, `*.scr`, `*.com`
- Installers: `*.msi`, `*.msp`
- Archives: `*.zip`, `*.rar`, `*.7z`
- And many more...

**Rationale**: While these files might be legitimate, they can also pose security risks if restored. Enable this for tighter security.

### Stage 7: Maximum File Size

**Condition**: `MaxFileSizeMB > 0`

**How It Works**:
- Compare file size to configured limit
- Files larger than limit are skipped
- Logged at Debug level

**Example**:
```json
"MaxFileSizeMB": 125
```
Files larger than 125 MB will be skipped.

## Junction Point Handling

### What Are Junction Points?

Windows junction points (reparse points) are special directory entries that redirect to other locations. Common examples:
- `Documents` → Points to OneDrive
- `My Pictures` → Points to actual Pictures location
- `AppData\Roaming` → Points to another location

### How ShardSafe Handles Them

1. **Detection**: Check `FileAttributes.ReparsePoint` attribute
2. **Skip**: Automatically skip junction points during enumeration
3. **Log**: Trace-level logging when skipped

**Benefits**:
- Prevents access denied errors
- Avoids following potentially infinite links
- Keeps backups focused on actual data

## AppData Exclusion

### Why Exclude AppData?

AppData (`%LOCALAPPDATA%`, `%APPDATA%`) contains:
- Application cache files
- Temporary data
- Application settings (often user-specific)
- Browser history and temp files
- Large databases (e.g., Email PST files)

### How It's Detected

```csharp
IsAppDataDirectory(path):
1. Check if path starts with LocalAppData
2. Check if path starts with AppData (Roaming)
3. Check if path contains "\AppData\"
```

### What's Still Backed Up

Important user data that's NOT in AppData:
- Documents
- Pictures
- Videos
- Desktop
- Downloads
- Projects
- User-created databases

## Filter Execution Order

**Critical**: Order matters!

```
File: "C:\Users\YourName\Documents\Important.doc"

1. Hidden Check → Not hidden ✅
2. System Data Check → Not AppData ✅
3. Per-Path Include → No filter defined ✅
4. Extension Check → *.doc not excluded ✅
5. Directory Check → Documents not excluded ✅
6. Malicious Check → Not enabled ✅
7. File Size Check → Under limit ✅
→ FILE COPIED ✅
```

```
File: "C:\Users\YourName\project\bin\Release\app.exe"

1. Hidden Check → Not hidden ✅
2. System Data Check → Not AppData ✅
3. Per-Path Include → No filter defined ✅
4. Extension Check → *.exe is excluded ❌
→ FILE SKIPPED ❌
```

## Filter Service Integration

The `FilterService` is used in two places:

### 1. During Enumeration
Used by `PathEnumerator` to pre-filter files before queueing for copy.

### 2. During Copy
Used by `DotNetCopyEngine` to double-check filtering before actual file copy.

**Why Both?**
- Enumeration filtering: Removes excluded files from consideration early
- Copy filtering: Safety net in case files are added to queue via other means

## Debugging Filters

### Enable Debug Logging

Check logs for filter decisions:

```
[DEBUG] Excluding hidden file: C:\Users\YourName\.cursor
[DEBUG] Excluding junction point: C:\Users\YourName\Documents\My Pictures
[DEBUG] File excluded by filter: C:\Users\YourName\project\bin\Release\app.exe
[DEBUG] Skipping AppData directory: C:\Users\YourName\AppData\Local
```

### Manual Testing

Use a test directory to verify filters:

```json
{
  "SourcePaths": ["C:\\test"],
  "PerPathFilters": {
    "C:\\test": {
      "Include": ["*.txt"],
      "Exclude": ["*temp*"]
    }
  }
}
```

Create test files:
```
C:\test\important.txt
C:\test\temp.txt
C:\test\file.exe
```

**Expected Results**:
- `important.txt` → Copied
- `temp.txt` → Excluded
- `file.exe` → Excluded

## Custom Filter Examples

### Example 1: Back Up Only Office Documents

```json
{
  "SourcePaths": ["C:\\Users\\YourName\\Documents"],
  "PerPathFilters": {
    "C:\\Users\\YourName\\Documents": {
      "Include": ["*.docx", "*.xlsx", "*.pptx", "*.pdf"],
      "Exclude": []
    }
  }
}
```

### Example 2: Exclude Virtual Machines

```json
{
  "DefaultExclusions": {
    "Extensions": [
      "*.vmdk", "*.vdi", "*.qcow2", "*.vhd", "*.vhdx"
    ]
  }
}
```

### Example 3: Back Up Only Photo Files

```json
{
  "SourcePaths": ["C:\\Users\\YourName\\Pictures"],
  "PerPathFilters": {
    "C:\\Users\\YourName\\Pictures": {
      "Include": ["*.jpg", "*.jpeg", "*.png", "*.raw", "*.cr2"],
      "Exclude": ["Thumbs.db"]
    }
  }
}
```

## Best Practices

1. **Start with defaults**: Default exclusions are designed for most use cases
2. **Use per-path filters**: Only override where necessary
3. **Test with small directories**: Verify filters before large backups
4. **Review logs**: Check filter decisions in debug logs
5. **Document custom filters**: Add comments to config for future reference

