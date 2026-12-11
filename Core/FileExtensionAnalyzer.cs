using System.Collections.Concurrent;

namespace ShardSafe.Core;

/// <summary>
/// Analyzes file extensions to provide statistics for debugging.
/// </summary>
public static class FileExtensionAnalyzer
{
    /// <summary>
    /// Analyzes a list of file paths and returns statistics by extension.
    /// </summary>
    public static Dictionary<string, int> AnalyzeExtensions(List<string> filePaths)
    {
        var stats = new ConcurrentDictionary<string, int>();
        
        Parallel.ForEach(filePaths, filePath =>
        {
            try
            {
                var extension = Path.GetExtension(filePath);
                
                if (string.IsNullOrEmpty(extension))
                {
                    stats.AddOrUpdate("(no extension)", 1, (key, val) => val + 1);
                }
                else
                {
                    // Normalize extension (lowercase, leading dot)
                    var normalized = extension.ToLowerInvariant();
                    stats.AddOrUpdate(normalized, 1, (key, val) => val + 1);
                }
            }
            catch
            {
                // Ignore errors while analyzing
            }
        });
        
        return new Dictionary<string, int>(stats);
    }
    
    /// <summary>
    /// Formats extension statistics for display.
    /// </summary>
    public static string FormatStats(Dictionary<string, int> stats)
    {
        var sorted = stats.OrderByDescending(kvp => kvp.Value);
        var lines = sorted.Select(kvp => $"  {kvp.Value:N0} files with extension {kvp.Key}");
        return string.Join(Environment.NewLine, lines);
    }
}
