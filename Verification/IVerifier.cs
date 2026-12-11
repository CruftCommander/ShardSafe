using ShardSafe.Core.Interfaces;

namespace ShardSafe.Verification;

/// <summary>
/// Verifies copied files by comparing hashes.
/// </summary>
public interface IVerifier
{
    /// <summary>
    /// Verify file by comparing source and destination hashes.
    /// </summary>
    Task<bool> VerifyFileAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verify all files in a backup.
    /// </summary>
    Task<VerificationResult> VerifyBackupAsync(string sourcePath, string destPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of verification.
/// </summary>
public class VerificationResult
{
    public int Verified { get; set; }
    public int Mismatched { get; set; }
    public List<string> Errors { get; set; } = new();
}

