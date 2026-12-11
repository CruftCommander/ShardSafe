using Microsoft.Extensions.Logging;
using ShardSafe.Core.Interfaces;
using ShardSafe.Verification;

namespace ShardSafe.Verification;

/// <summary>
/// Verifies copied files by comparing SHA-256 hashes.
/// </summary>
public class Verifier : IVerifier
{
    private readonly IHasher _hasher;
    private readonly ILogger<Verifier> _logger;

    public Verifier(IHasher hasher, ILogger<Verifier> logger)
    {
        _hasher = hasher;
        _logger = logger;
    }

    public async Task<bool> VerifyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath))
        {
            _logger.LogError("Source file does not exist: {SourcePath}", sourcePath);
            return false;
        }

        if (!File.Exists(destPath))
        {
            _logger.LogError("Destination file does not exist: {DestPath}", destPath);
            return false;
        }

        try
        {
            // Compute hashes
            var sourceHash = await _hasher.ComputeHashAsync(sourcePath, cancellationToken);
            var destHash = await _hasher.ComputeHashAsync(destPath, cancellationToken);

            if (sourceHash == destHash)
            {
                _logger.LogDebug("File verified successfully: {DestPath}", destPath);
                return true;
            }
            else
            {
                _logger.LogError("Hash mismatch for {DestPath}: source={SourceHash}, dest={DestHash}", 
                    destPath, sourceHash, destHash);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying file {SourcePath} -> {DestPath}", sourcePath, destPath);
            return false;
        }
    }

    public async Task<VerificationResult> VerifyBackupAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default)
    {
        var result = new VerificationResult();

        _logger.LogInformation("Starting backup verification from {SourcePath} to {DestPath}", sourcePath, destPath);

        if (!Directory.Exists(sourcePath))
        {
            _logger.LogError("Source path does not exist: {SourcePath}", sourcePath);
            result.Errors.Add($"Source path does not exist: {sourcePath}");
            return result;
        }

        if (!Directory.Exists(destPath))
        {
            _logger.LogError("Destination path does not exist: {DestPath}", destPath);
            result.Errors.Add($"Destination path does not exist: {destPath}");
            return result;
        }

        var sourceFiles = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);
        var processed = 0;

        foreach (var sourceFile in sourceFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Compute relative path
            var relativePath = Path.GetRelativePath(sourcePath, sourceFile);
            var destFile = Path.Combine(destPath, relativePath);

            if (File.Exists(destFile))
            {
                var verified = await VerifyFileAsync(sourceFile, destFile, cancellationToken);
                if (verified)
                {
                    result.Verified++;
                }
                else
                {
                    result.Mismatched++;
                    result.Errors.Add($"Hash mismatch: {relativePath}");
                }
            }
            else
            {
                result.Mismatched++;
                result.Errors.Add($"File not found in destination: {relativePath}");
                _logger.LogWarning("File not found in destination: {RelativePath}", relativePath);
            }

            processed++;
            if (processed % 100 == 0)
            {
                _logger.LogInformation("Verified {Processed} / {Total} files", processed, sourceFiles.Length);
            }
        }

        _logger.LogInformation("Verification completed: {Verified} verified, {Mismatched} mismatched",
            result.Verified, result.Mismatched);

        return result;
    }
}

