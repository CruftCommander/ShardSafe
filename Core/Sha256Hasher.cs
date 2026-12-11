using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.Core;

/// <summary>
/// Implements SHA-256 hashing.
/// </summary>
public class Sha256Hasher : IHasher
{
    private readonly ILogger<Sha256Hasher> _logger;

    public Sha256Hasher(ILogger<Sha256Hasher> logger)
    {
        _logger = logger;
    }

    public async Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        
        stream.Position = 0;
        var hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
        
        return Convert.ToHexString(hashBytes);
    }

    public async Task<string> ComputeHashAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        using var fileStream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 8192,
            useAsync: true);

        _logger.LogDebug("Computing SHA-256 for {FilePath}", filePath);
        return await ComputeHashAsync(fileStream, cancellationToken);
    }
}

