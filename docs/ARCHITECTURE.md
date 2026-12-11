# ShardSafe Architecture

## Overview

ShardSafe is a Windows 10/11-focused backup orchestrator that safely copies user and project data to NAS (UNC) or USB/removable destinations with robust filtering, inline cryptographic verification, and comprehensive space checks.

## System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                      BackupOrchestrator                       │
│                  (Orchestration Layer)                        │
└────────┬────────────┬────────────┬────────────┬─────────────┘
         │            │            │            │
         ▼            ▼            ▼            ▼
    ┌─────────┐  ┌──────────┐  ┌────────┐  ┌──────────┐
    │Discovery│  │SpaceCheck│  │  Copy   │  │Verifier │
    │ Service │  │  Service │  │  Engines│  │ Service │
    └─────────┘  └──────────┘  └────────┘  └──────────┘
         │            │            │            │
         ▼            ▼            ▼            ▼
    ┌─────────┐  ┌──────────┐  ┌────────┐  ┌──────────┐
    │ Path    │  │ Estimator│  │Robocopy│  │  Hash   │
    │Enumerator│ │          │  │ Adapter│  │ Generator│
    └─────────┘  └──────────┘  └────────┘  └──────────┘
         │                                          
         ▼                                          
    ┌─────────┐                           
    │ Filter  │                           
    │ Service │                           
    └─────────┘                           
```

## Component Responsibilities

### Orchestration Layer

#### BackupOrchestrator (`Orchestration/BackupOrchestrator.cs`)
- **Purpose**: Main entry point for backup operations
- **Responsibilities**:
  - Coordinates backup lifecycle (Discovery → Estimation → Space Check → Copy → Verify → Summary)
  - Manages exit codes and error reporting
  - Generates backup summary reports

**Lifecycle Flow**:
1. **Discovery Phase**: Finds important user paths if not configured
2. **Estimation Phase**: Calculates required space
3. **Space Check Phase**: Verifies destination has sufficient space + headroom
4. **Copy Phase**: Executes file copy operations
5. **Verification Phase**: Validates copied files (inline or post-copy)
6. **Summary Phase**: Generates backup report

### Path Enumerator

#### PathEnumerator (`Core/PathEnumerator.cs`)
- **Purpose**: Recursively enumerates files from source paths
- **Key Features**:
  - **Junction Point Detection**: Automatically skips Windows junction points (Documents, My Pictures, etc.)
  - **AppData Exclusion**: Skips `%USERPROFILE%\AppData` directories entirely
  - **Loop Detection**: Prevents infinite recursion from reparse points
  - **Error Handling**: Gracefully handles access denied errors

**Algorithm**:
```
1. Check if path is junction point → Skip
2. Check if path is AppData directory → Skip
3. Check if path has been visited → Skip (loop prevention)
4. Add to visited set
5. Enumerate files in directory
6. Recursively enumerate subdirectories
7. Handle UnauthorizedAccessException gracefully
```

### Filter Service

#### FilterService (`Core/FilterService.cs`)
- **Purpose**: Determines if files should be included in backup
- **Filter Chain Order**:
  1. Hidden files (if `ExcludeHidden` enabled)
  2. System data paths (if `ExcludeDefaultSystemData` enabled)
  3. Per-path include patterns
  4. Default exclusions (file extensions + directories)
  5. Malicious file types (if `IgnoreMaliciousTypes` enabled)

**Configuration Sources**:
- `BackupConfiguration.DefaultExclusions` - Global exclusions
- `BackupConfiguration.PerPathFilters` - Path-specific filters
- `BackupConfiguration.ExcludeHidden` - Dot-prefix and hidden attribute files
- `BackupConfiguration.IgnoreMaliciousTypes` - Potentially dangerous files

### Copy Engines

#### CopyOrchestrator (`CopyEngine/CopyOrchestrator.cs`)
- **Purpose**: Selects and manages copy engines
- **Engine Priority**:
  1. **Robocopy Adapter** (if available) - Native Windows tool
  2. **.NET Copy Engine** (fallback) - Pure C# implementation

**Features**:
- Automatic fallback on failure
- Transparent engine switching
- Consistent interface via `ICopyEngine`

#### DotNetCopyEngine (`CopyEngine/DotNetCopyEngine.cs`)
- **Purpose**: Pure C# file copy implementation
- **Features**:
  - File filtering integration
  - Junction point detection during recursion
  - Max file size filtering
  - Retry policy integration
  - Metadata preservation (timestamps)
  - Progress tracking via `CopyResult`

**Copy Flow**:
```
For each file:
  1. Check if file exists
  2. Apply filter service (exclude if needed)
  3. Check max file size (skip if too large)
  4. Execute copy with retry policy
  5. Preserve timestamps
  6. Track result (copied/skipped/failed)
```

#### RobocopyAdapter (`CopyEngine/RobocopyAdapter.cs`)
- **Purpose**: Wraps Windows Robocopy utility
- **Advantages**:
  - Fast and efficient for large file counts
  - Built-in differential copy support
  - Native Windows integration
  - Proven reliability

**Robocopy Flags Used**:
- `/E` - Copy subdirectories including empty
- `/COPY:DAT` - Copy Data, Attributes, Timestamps
- `/DCOPY:DAT` - Copy directory timestamps
- `/Z` - Resume mode for network copies
- `/R:n` - Retry count
- `/NP` - No progress display
- `/NDL` - No directory logging

### Verification

#### Verifier (`Verification/Verifier.cs`)
- **Purpose**: Cryptographic verification of copied files
- **Modes**:
  - **Inline**: Verify during copy (default)
  - **PostCopy**: Verify after all files copied

**Algorithm**:
```
1. Calculate SHA-256 hash of source file
2. Calculate SHA-256 hash of destination file
3. Compare hashes
4. Report match/mismatch
```

### Space Management

#### SpaceEstimator (`SpaceCheck/SpaceEstimator.cs`)
- **Purpose**: Estimates space required before backup
- **Methods**:
  1. **Robocopy Estimate** (if available): Uses `robocopy /L` for fast estimate
  2. **Enumeration Method** (fallback): Sums file sizes from enumeration

#### SpaceChecker (`SpaceCheck/SpaceChecker.cs`)
- **Purpose**: Verifies destination has sufficient space
- **Features**:
  - UNC path support via P/Invoke
  - Headroom calculation (required space × (1 + headroom%))
  - Throws exception if insufficient space

## Data Flow

### Backup Operation Flow

```
1. User runs ShardSafe.exe
   ↓
2. Program.cs loads configuration
   ↓
3. BackupOrchestrator.RunAsync() called
   ↓
4. Discovery Service (if no SourcePaths configured)
   ↓
5. Space Estimator calculates required space
   ↓
6. Space Checker validates destination
   ↓
7. For each SourcePath:
   └─> CopyOrchestrator.CopyDirectoryAsync()
       └─> PathEnumerator.EnumerateFilesAsync()
       └─> For each file:
           └─> FilterService.ShouldInclude()
           └─> Check max file size
           └─> Copy file with retry
           └─> Verify (inline mode)
   ↓
8. Post-copy verification (if mode = PostCopy)
   ↓
9. Generate summary report
   ↓
10. Return exit code
```

### File Filtering Flow

```
File Path Input
   ↓
Hidden File Check (if enabled)
   ↓ Yes → Excluded
   ↓ No
System Data Check (if enabled)
   ↓ Yes → Excluded
   ↓ No
Per-Path Include Patterns
   ↓ No match → Excluded
   ↓ Match
File Extension Check (DefaultExclusions)
   ↓ Match → Excluded
   ↓ No
Directory Pattern Check
   ↓ Match → Excluded
   ↓ No
Malicious Type Check (if enabled)
   ↓ Match → Excluded
   ↓ No
✅ FILE INCLUDED
```

## Error Handling

### Exception Hierarchy

```
System.Exception
  ├─ InvalidOperationException
  │    ├─ Configuration validation errors
  │    └─ Insufficient space errors
  ├─ UnauthorizedAccessException
  │    └─ Handled gracefully, logged, skipped
  ├─ IOException
  │    └─ Retry with exponential backoff
  └─ DirectoryNotFoundException
       └─ Logged and skipped
```

### Retry Policy

- **Max Retries**: Configurable (default: 3)
- **Backoff**: Exponential with jitter
- **Base Delay**: 500ms
- **Max Delay**: 30 seconds

## Security Considerations

1. **No Deletion**: Application NEVER deletes source files
2. **Junction Point Safety**: Prevents following malicious junctions
3. **Path Validation**: Ensures absolute paths only
4. **Credential Management**: Uses Windows Credential Manager or environment variables
5. **Read-Only Operations**: Only reads from source, writes to destination

## Performance Characteristics

### Space Estimation
- **Robocopy**: ~O(1) - Constant time for directory scan
- **Enumeration**: O(n) - Linear with directory tree size

### Copy Operations
- **Single-threaded**: Sequential file copying
- **I/O Bound**: Limited by disk/network speed
- **Retry Overhead**: Minimal (only on failure)

### Memory Usage
- **Enumeration**: Loads all file paths into memory
- **Copy Buffers**: 8KB streams per file
- **Logging**: Dual sinks (console + file)

## Future Enhancements

1. **Parallel Copying**: Multi-threaded copy operations
2. **Progress Display**: Real-time file count and percentage
3. **Dynamic Worker Scaling**: Adjust parallelism based on disk usage
4. **Dry-Run Mode**: Preview what would be backed up
5. **Hash Verification Output**: Debug mode showing hash matches

