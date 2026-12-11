using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using ShardSafe.Discovery;

namespace ShardSafe.Discovery;

/// <summary>
/// Discovers important paths on Windows (Known Folders, OneDrive, redirection).
/// </summary>
public class DiscoveryService : IDiscoveryService
{
    private readonly ILogger<DiscoveryService> _logger;

    public DiscoveryService(ILogger<DiscoveryService> logger)
    {
        _logger = logger;
    }

    public async Task<List<DiscoveredPath>> DiscoverPathsAsync()
    {
        var discoveredPaths = new List<DiscoveredPath>();

        await Task.Run(() =>
        {
            // Discover Known Folders
            discoveredPaths.AddRange(DiscoverKnownFolders());

            // Discover OneDrive
            discoveredPaths.AddRange(DiscoverOneDrivePaths());

            // Discover folder redirection
            discoveredPaths.AddRange(DiscoverFolderRedirection());

            // Add custom paths
            discoveredPaths.AddRange(DiscoverCustomPaths());
        });

        // Remove duplicates
        return discoveredPaths
            .GroupBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
    }

    public bool IsOneDrivePath(string path)
    {
        var oneDriveRoot = Environment.GetEnvironmentVariable("OneDrive");
        if (!string.IsNullOrEmpty(oneDriveRoot) && path.StartsWith(oneDriveRoot, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var userProfile = Environment.GetEnvironmentVariable("USERPROFILE");
        if (!string.IsNullOrEmpty(userProfile))
        {
            var oneDrivePath = Path.Combine(userProfile, "OneDrive");
            if (Directory.Exists(oneDrivePath) && path.StartsWith(oneDrivePath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private List<DiscoveredPath> DiscoverKnownFolders()
    {
        var folders = new List<DiscoveredPath>();

        try
        {
            // Desktop
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            if (Directory.Exists(desktop))
            {
                folders.Add(new DiscoveredPath { Path = desktop, Type = "KnownFolder", Recommended = true });
            }

            // Documents
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (Directory.Exists(documents))
            {
                folders.Add(new DiscoveredPath { Path = documents, Type = "KnownFolder", Recommended = true });
            }

            // Pictures
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (Directory.Exists(pictures))
            {
                folders.Add(new DiscoveredPath { Path = pictures, Type = "KnownFolder", Recommended = true });
            }

            // Videos
            var videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            if (Directory.Exists(videos))
            {
                folders.Add(new DiscoveredPath { Path = videos, Type = "KnownFolder", Recommended = false });
            }

            // Music
            var music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (Directory.Exists(music))
            {
                folders.Add(new DiscoveredPath { Path = music, Type = "KnownFolder", Recommended = false });
            }

            // Downloads
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloads))
            {
                folders.Add(new DiscoveredPath { Path = downloads, Type = "KnownFolder", Recommended = true });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error discovering Known Folders");
        }

        return folders;
    }

    private List<DiscoveredPath> DiscoverOneDrivePaths()
    {
        var folders = new List<DiscoveredPath>();

        try
        {
            var oneDrive = Environment.GetEnvironmentVariable("OneDrive");
            if (!string.IsNullOrEmpty(oneDrive) && Directory.Exists(oneDrive))
            {
                folders.Add(new DiscoveredPath { Path = oneDrive, Type = "OneDrive", Recommended = true });
            }

            var userProfile = Environment.GetEnvironmentVariable("USERPROFILE");
            if (!string.IsNullOrEmpty(userProfile))
            {
                var oneDrivePath = Path.Combine(userProfile, "OneDrive");
                if (Directory.Exists(oneDrivePath) && !Path.Equals(oneDrivePath, oneDrive))
                {
                    folders.Add(new DiscoveredPath { Path = oneDrivePath, Type = "OneDrive", Recommended = true });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error discovering OneDrive paths");
        }

        return folders;
    }

    private List<DiscoveredPath> DiscoverFolderRedirection()
    {
        var folders = new List<DiscoveredPath>();

        if (!OperatingSystem.IsWindows())
        {
            return folders;
        }

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
            if (key != null)
            {
                foreach (var valueName in key.GetValueNames())
                {
                    var value = key.GetValue(valueName);
                    if (value is string path && !string.IsNullOrEmpty(path) && path.StartsWith(@"\\"))
                    {
                        // UNC path detected
                        if (Directory.Exists(path))
                        {
                            folders.Add(new DiscoveredPath { Path = path, Type = "Redirection", Recommended = true });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error discovering folder redirection");
        }

        return folders;
    }

    private List<DiscoveredPath> DiscoverCustomPaths()
    {
        var folders = new List<DiscoveredPath>();

        // Common project directories
        var commonPaths = new[]
        {
            @"C:\src",
            @"C:\wamp64\www",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? "", "source", "repos")
        };

        foreach (var path in commonPaths)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            {
                folders.Add(new DiscoveredPath { Path = path, Type = "Custom", Recommended = true });
            }
        }

        return folders;
    }
}

