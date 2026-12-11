# ShardSafe Troubleshooting Guide

## Common Issues and Solutions

### Issue: Configuration validation failed - BackupTarget is required

**Error Message**:
```
Configuration validation failed: BackupTarget is required; At least one SourcePath is required
```

**Cause**: Config file doesn't exist or is incomplete.

**Solution**:
1. Check if config file exists at `C:\ProgramData\ShardSafe\config.json`
2. If missing, run the application once to auto-generate it
3. Edit the config file and add:
   - `BackupTarget`: Your backup destination path
   - `SourcePaths`: At least one source directory

**Example Fix**:
```json
{
  "BackupTarget": "\\\\nas\\backups\\ShardSafe",
  "SourcePaths": ["C:\\Users\\YourName"],
  ...
}
```

### Issue: Access denied to [directory]

**Error Message**:
```
Access denied to C:\Users\YourName\Documents\My Pictures
Access denied to C:\Users\YourName\AppData\...
```

**Cause**: These are Windows junction points or require admin privileges.

**Status**: FIXED as of latest version.

**What Changed**:
- Junction point detection now skips these automatically
- AppData directories are automatically excluded
- Errors no longer thrown, silently skipped

**If Still Occurring**:
- Ensure you're running the latest version
- Check that `ExcludeHidden = true` in config
- Verify `ExcludeDefaultSystemData = true`

### Issue: Robocopy not found

**Warning Message**:
```
Robocopy not found, using .NET copy engine
```

**Cause**: Robocopy utility not in PATH.

**Impact**: Minimal - .NET copy engine works fine.

**Solutions**:
1. **Do nothing**: .NET engine is feature-complete
2. **Install Robocopy**:
   - Robocopy comes with Windows 10/11 by default
   - Try running `robocopy /?` in command prompt
   - If not found, install Windows Server resources pack

**Recommendation**: Leave it as-is. .NET engine has more features (filtering, junction detection).

### Issue: Destination path does not exist

**Error Message**:
```
DirectoryNotFoundException: Could not find a part of the path
```

**Cause**: Backup destination doesn't exist or is unreachable.

**Solutions**:
1. **UNC Path**: Ensure network path is accessible
   - Map network drive: `net use Z: \\server\share`
   - Test: `dir Z:\`

2. **Create Directory**: Run with admin privileges to create directories

3. **Check Credentials**:
   - For NAS: Add credentials to Credential Manager
   - Or set environment variables:
     ```powershell
     $env:SHARDSAFE_NAS_USER = "username"
     $env:SHARDSAFE_NAS_PASS = "password"
     ```

### Issue: Insufficient space error

**Error Message**:
```
Insufficient space: required X bytes, free Y bytes
```

**Cause**: Destination doesn't have enough free space including headroom.

**Solution**:
1. **Increase free space**: Delete old backups or add storage
2. **Reduce headroom**: Lower `HeadroomPercent` (not recommended)
3. **Exclude more files**: Add more exclusions to reduce backup size
4. **Use MaxFileSizeMB**: Skip large files
   ```json
   {
     "MaxFileSizeMB": 100
   }
   ```

### Issue: Files are being skipped unexpectedly

**Symptom**: Important files not being backed up.

**Diagnosis**:
1. Check filter configuration
2. Review debug logs for filter decisions
3. Verify file extensions aren't excluded

**Debug Logs**:
```
[DEBUG] File excluded by filter: C:\path\to\file.ext
[TRACE] Excluding hidden file: C:\path\to\.file
```

**Common Causes**:
- File extension in exclusion list
- Directory name in exclusion list
- Per-path filter excluding it
- File too large (`MaxFileSizeMB`)

**Solution**:
Review `DefaultExclusions` in config:
```json
{
  "DefaultExclusions": {
    "Extensions": [
      // Remove file types you want backed up
    ]
  }
}
```

### Issue: NTUSER.DAT access errors

**Error Message**:
```
The process cannot access the file 'NTUSER.DAT' because it is being used by another process
```

**Cause**: User registry hive in use by Windows.

**Status**: Expected - this file should not be backed up.

**Solution**: Add to exclusions (already excluded by default):
```json
{
  "DefaultExclusions": {
    "Extensions": ["*.DAT"]
  }
}
```

### Issue: Slow backup performance

**Symptom**: Backup takes very long time.

**Cause**: Sequential file copying, large files, or network latency.

**Diagnosis**:
1. Check log for file count and size
2. Monitor network utilization
3. Check destination disk performance

**Solutions**:
1. **Use local test first**: Test on local disk before NAS
2. **Reduce file count**: Add more exclusions
3. **Skip large files**: Set `MaxFileSizeMB`
4. **Check network**: Ensure stable connection

**Note**: Parallel copying not yet implemented (future feature).

### Issue: Files changed during backup

**Warning Message**:
```
Error copying file: file is locked
```

**Cause**: File was modified or locked during backup.

**Status**: Handled automatically.

**What Happens**:
- Retry policy attempts automatic retry
- If still locked, file is skipped
- Next backup will catch it

**Solution**: This is expected behavior. No action needed.

### Issue: Log files growing too large

**Symptom**: Log directory filling up.

**Configuration**:
```json
{
  "Logging": {
    "RotateSizeMB": 50,
    "CopyToDestination": false
  }
}
```

**Manual Cleanup**:
```powershell
# View logs
dir $env:APPDATA\ShardSafe\Logs

# Delete old logs
Remove-Item $env:APPDATA\ShardSafe\Logs\*.log -Force
```

### Issue: Cannot create config directory

**Error Message**:
```
Access to the path 'C:\ProgramData\ShardSafe\config.json' is denied
```

**Cause**: Insufficient permissions.

**Solution**: Run with administrator privileges:
```powershell
Start-Process powershell -Verb RunAs -ArgumentList "ShardSafe.exe"
```

### Issue: Hash verification failures

**Error Message**:
```
Hash mismatch for file: [path]
```

**Cause**: File was corrupted during copy or modified during verification.

**What to Do**:
1. Check source file hash manually
2. Verify destination file exists and is complete
3. Check for disk errors
4. Retry backup
5. Check logs for I/O errors

**Status**: Important to investigate - indicates data corruption risk.

### Issue: "The requested operation requires elevation"

**Error Message**:
```
Access to the path requires elevation
```

**Cause**: Need admin privileges for ProgramData directory.

**Solution**: Always run with elevated privileges.

**PowerShell**:
```powershell
Start-Process "ShardSafe.exe" -Verb RunAs
```

**Batch File**:
```batch
@echo off
net session >nul 2>&1
if %errorLevel% == 0 (
    ShardSafe.exe
) else (
    powershell Start-Process "%~f0" -Verb runAs
)
```

## Debug Mode

### Enable Debug Logging

Edit config to increase log level:

```json
{
  "Logging": {
    "Level": "Debug"
  }
}
```

### View Logs

**Location**: `%APPDATA%\ShardSafe\Logs\`

**Files**:
- `ShardSafe_YYYYMMDD.log` - Human-readable log
- `ShardSafe_YYYYMMDD.jsonl` - Structured JSON log

**View Recent Logs**:
```powershell
Get-Content "$env:APPDATA\ShardSafe\Logs\ShardSafe_$(Get-Date -Format 'yyyyMMdd').log" -Tail 50
```

## Getting Help

### Information to Provide

When reporting issues, include:

1. **Configuration** (sanitized):
   ```json
   {
     "BackupTarget": "[redacted]",
     "SourcePaths": ["[sanitized]"],
     "MaxFileSizeMB": 0
   }
   ```

2. **Logs**: Latest log file from `%APPDATA%\ShardSafe\Logs\`

3. **Error Messages**: Full exception stack traces

4. **Environment**:
   - Windows version
   - .NET version: `dotnet --version`
   - Whether running as admin

5. **What You Expected**: Described behavior

6. **What Actually Happened**: Actual behavior

### Log Analysis

**Check for common patterns**:

```powershell
# Find errors
Select-String -Path "$env:APPDATA\ShardSafe\Logs\*.log" -Pattern "ERR"

# Find access denied
Select-String -Path "$env:APPDATA\ShardSafe\Logs\*.log" -Pattern "Access denied"

# Find skipped files
Select-String -Path "$env:APPDATA\ShardSafe\Logs\*.log" -Pattern "Skipping"
```

## Performance Optimization

### Reduce Backup Size

1. **Add exclusions**:
   ```json
   {
     "MaxFileSizeMB": 100,
     "DefaultExclusions": {
       "Extensions": ["*.zip", "*.rar", "*.7z"]
     }
   }
   ```

2. **Exclude build directories**:
   ```json
   {
     "DefaultExclusions": {
       "Directories": ["bin", "obj", "node_modules", ".git"]
     }
   }
   ```

3. **Use per-path filters**:
   Only back up specific file types per directory

### Improve Speed

1. **Test locally first**: Copy to local disk first
2. **Use wired connection**: For NAS backups
3. **Reduce logging**: Lower log level
4. **Close other applications**: Free up I/O resources

## Backup Integrity

### Verify Backups

After backup completes, check:

1. **Summary File**: Located at destination
   ```
   BackupSummary_YYYYMMDD_HHMMSS.txt
   ```

2. **File Count**: Compare source and destination
   ```powershell
   Get-ChildItem C:\source -Recurse -File | Measure-Object
   Get-ChildItem \\destination -Recurse -File | Measure-Object
   ```

3. **Hash Verification**: Enable `VerificationMode = "Inline"`

### Restore Test

Periodically test restoring a few files to verify backup integrity.

## Security Considerations

### Credentials

Never commit credentials to config file. Use:

1. **Credential Manager** (recommended):
   ```powershell
   cmdkey /add:target /user:username /pass:password
   ```

2. **Environment Variables**:
   ```powershell
   $env:SHARDSAFE_NAS_USER = "username"
   $env:SHARDSAFE_NAS_PASS = "password"
   ```

### Network Security

- Use encrypted network shares
- Verify NAS is on trusted network
- Use VPN if accessing over internet

### File Permissions

- Application runs with user's permissions
- Cannot access files user doesn't have permission to read
- This is intentional security feature

