using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ShardSafe.Config;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.Core;

/// <summary>
/// Implements filtering with include→exclude→malicious chain.
/// </summary>
public class FilterService : IFilterService
{
    private readonly BackupConfiguration _config;
    private readonly ILogger<FilterService> _logger;

    public FilterService(BackupConfiguration config, ILogger<FilterService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool ShouldInclude(string filePath, string? parentPath = null)
    {
        var fileName = Path.GetFileName(filePath);
        var directoryName = Path.GetDirectoryName(filePath);

        // 1. Check if file is hidden and ExcludeHidden is true
        if (_config.ExcludeHidden)
        {
            if (fileName.StartsWith('.') || IsHidden(filePath))
            {
                _logger.LogTrace("Excluding hidden file: {FilePath}", filePath);
                return false;
            }
        }

        // 2. Check default system data exclusions
        if (_config.ExcludeDefaultSystemData)
        {
            if (IsSystemDataPath(filePath))
            {
                _logger.LogTrace("Excluding system data path: {FilePath}", filePath);
                return false;
            }
        }

        // 3. Get per-path filter if exists
        var perPathFilter = GetPerPathFilter(filePath);

        // 4. Apply include patterns (if any)
        if (perPathFilter?.Include.Count > 0 && !MatchesPatterns(filePath, perPathFilter.Include))
        {
            _logger.LogTrace("File not in include patterns: {FilePath}", filePath);
            return false;
        }

        // 5. Apply exclude patterns
        var allExcludes = new List<string>();
        if (_config.DefaultExclusions?.Extensions != null)
        {
            allExcludes.AddRange(_config.DefaultExclusions.Extensions);
        }
        if (perPathFilter?.Exclude != null)
        {
            allExcludes.AddRange(perPathFilter.Exclude);
        }

        if (allExcludes.Count > 0 && MatchesPatterns(filePath, allExcludes))
        {
            _logger.LogTrace("File matches exclude pattern: {FilePath}", filePath);
            return false;
        }

        // 6. Check default directory exclusions
        if (_config.DefaultExclusions?.Directories != null)
        {
            if (IsInExcludedDirectory(filePath, _config.DefaultExclusions.Directories))
            {
                _logger.LogTrace("File in excluded directory: {FilePath}", filePath);
                return false;
            }
        }

        // 7. Check malicious types if enabled
        if (_config.IgnoreMaliciousTypes && _config.MaliciousExtensions != null)
        {
            if (MatchesPatterns(filePath, _config.MaliciousExtensions))
            {
                _logger.LogTrace("File matches malicious extension: {FilePath}", filePath);
                return false;
            }
        }

        return true;
    }

    private bool IsHidden(string filePath)
    {
        try
        {
            var attr = File.GetAttributes(filePath);
            return (attr & System.IO.FileAttributes.Hidden) == System.IO.FileAttributes.Hidden;
        }
        catch
        {
            return false;
        }
    }

    private bool IsSystemDataPath(string filePath)
    {
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        var localAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        var programData = Environment.GetEnvironmentVariable("ProgramData") ?? @"C:\ProgramData";

        return filePath.StartsWith(appData, StringComparison.OrdinalIgnoreCase) ||
               filePath.StartsWith(localAppData, StringComparison.OrdinalIgnoreCase) ||
               filePath.StartsWith(programData, StringComparison.OrdinalIgnoreCase);
    }

    private PerPathFilter? GetPerPathFilter(string filePath)
    {
        // Check if file path matches any configured per-path filter
        foreach (var kvp in _config.PerPathFilters)
        {
            if (filePath.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }
        return null;
    }

    private bool MatchesPatterns(string filePath, List<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            if (MatchesPattern(filePath, pattern))
            {
                return true;
            }
        }
        return false;
    }

    private bool MatchesPattern(string filePath, string pattern)
    {
        // Convert glob pattern to regex
        // Handle wildcards: * matches any characters, ? matches single character
        var regexPattern = "^" + Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".") + "$";

        try
        {
            var regex = new Regex(regexPattern, RegexOptions.IgnoreCase);
            
            // Check against filename
            var fileName = Path.GetFileName(filePath);
            if (regex.IsMatch(fileName))
            {
                return true;
            }

            // Check against full path
            if (regex.IsMatch(filePath))
            {
                return true;
            }
        }
        catch
        {
            // Invalid regex pattern, skip
        }

        return false;
    }

    private bool IsInExcludedDirectory(string filePath, List<string> excludedDirs)
    {
        foreach (var dir in excludedDirs)
        {
            // Check if the file path contains the excluded directory
            if (filePath.Contains($"\\{dir}\\", StringComparison.OrdinalIgnoreCase) ||
                filePath.Contains($"/{dir}/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}

