using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace ShardSafe.SpaceCheck;

/// <summary>
/// Checks free space on destination using P/Invoke for UNC and DriveInfo for local paths.
/// </summary>
public class SpaceChecker : ISpaceChecker
{
    private readonly ILogger<SpaceChecker> _logger;

    public SpaceChecker(ILogger<SpaceChecker> logger)
    {
        _logger = logger;
    }

    public async Task<long> GetFreeBytesAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path cannot be empty", nameof(path));
        }

        return await Task.Run(() =>
        {
            // Check if UNC path
            if (path.StartsWith(@"\\"))
            {
                return GetUncFreeBytes(path);
            }

            // Local/USB path
            return GetLocalFreeBytes(path);
        });
    }

    public async Task<long> GetTotalBytesAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path cannot be empty", nameof(path));
        }

        return await Task.Run(() =>
        {
            // Check if UNC path
            if (path.StartsWith(@"\\"))
            {
                return GetUncTotalBytes(path);
            }

            // Local/USB path
            return GetLocalTotalBytes(path);
        });
    }

    private long GetUncFreeBytes(string path)
    {
        try
        {
            // Extract server and share from UNC path
            // Format: \\server\share\path...
            var parts = path.Substring(2).Split('\\', 2);
            if (parts.Length < 2)
            {
                _logger.LogWarning("Invalid UNC path format: {Path}", path);
                return -1;
            }

            var server = parts[0];
            var share = parts[1];

            _logger.LogDebug("Querying free space for UNC path: \\\\{Server}\\{Share}", server, share);

            // Use GetDiskFreeSpaceEx
            if (!PathExistsUnc(path))
            {
                _logger.LogWarning("UNC path does not exist: {Path}", path);
                return -1;
            }

            if (GetDiskFreeSpaceEx(path, out ulong freeBytes, out _, out _))
            {
                _logger.LogDebug("Free space on {Path}: {FreeBytes:N0} bytes", path, freeBytes);
                return (long)freeBytes;
            }
            else
            {
                var error = Marshal.GetLastWin32Error();
                _logger.LogWarning("GetDiskFreeSpaceEx failed for {Path}, error: {Error}", path, error);
                return -1;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying UNC free space for {Path}", path);
            return -1;
        }
    }

    private long GetUncTotalBytes(string path)
    {
        try
        {
            if (!PathExistsUnc(path))
            {
                return -1;
            }

            if (GetDiskFreeSpaceEx(path, out _, out _, out ulong totalBytes))
            {
                return (long)totalBytes;
            }
            else
            {
                return -1;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying UNC total space for {Path}", path);
            return -1;
        }
    }

    private long GetLocalFreeBytes(string path)
    {
        try
        {
            // Extract drive/volume from path
            var driveInfo = new DriveInfo(path);
            if (driveInfo.IsReady)
            {
                var freeBytes = driveInfo.AvailableFreeSpace;
                _logger.LogDebug("Free space on {Path}: {FreeBytes:N0} bytes", path, freeBytes);
                return freeBytes;
            }
            else
            {
                _logger.LogWarning("Drive is not ready: {Path}", path);
                return -1;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying local free space for {Path}", path);
            return -1;
        }
    }

    private long GetLocalTotalBytes(string path)
    {
        try
        {
            var driveInfo = new DriveInfo(path);
            if (driveInfo.IsReady)
            {
                return driveInfo.TotalSize;
            }
            else
            {
                return -1;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying local total space for {Path}", path);
            return -1;
        }
    }

    private bool PathExistsUnc(string uncPath)
    {
        try
        {
            // Check if parent path exists before trying to access
            var parentPath = Path.GetDirectoryName(uncPath);
            if (string.IsNullOrEmpty(parentPath))
            {
                parentPath = uncPath;
            }

            return Directory.Exists(parentPath);
        }
        catch
        {
            return false;
        }
    }

    // P/Invoke declarations for GetDiskFreeSpaceEx
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string lpDirectoryName,
        out ulong lpFreeBytesAvailable,
        out ulong lpTotalNumberOfBytes,
        out ulong lpTotalNumberOfFreeBytes);
}

