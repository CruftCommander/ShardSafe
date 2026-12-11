namespace ShardSafe.Credentials;

/// <summary>
/// Provides credentials from various sources (Credential Manager, environment variables).
/// </summary>
public interface ICredentialProvider
{
    /// <summary>
    /// Get username and password from configured source.
    /// </summary>
    Task<(string? username, string? password)?> GetCredentialsAsync();
}

