namespace ShardSafe.Core.Interfaces;

/// <summary>
/// Defines hash computation interface.
/// </summary>
public interface IHasher
{
    /// <summary>
    /// Compute SHA-256 hash of file stream.
    /// </summary>
    Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compute SHA-256 hash of file.
    /// </summary>
    Task<string> ComputeHashAsync(string filePath, CancellationToken cancellationToken = default);
}

