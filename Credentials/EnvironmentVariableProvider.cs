using Microsoft.Extensions.Logging;
using ShardSafe.Credentials;

namespace ShardSafe.Credentials;

/// <summary>
/// Retrieves credentials from environment variables.
/// </summary>
public class EnvironmentVariableProvider : ICredentialProvider
{
    private readonly string _usernameVar;
    private readonly string _passwordVar;
    private readonly ILogger<EnvironmentVariableProvider> _logger;

    public EnvironmentVariableProvider(string usernameVar, string passwordVar, ILogger<EnvironmentVariableProvider> logger)
    {
        _usernameVar = usernameVar;
        _passwordVar = passwordVar;
        _logger = logger;
    }

    public Task<(string? username, string? password)?> GetCredentialsAsync()
    {
        var username = Environment.GetEnvironmentVariable(_usernameVar);
        var password = Environment.GetEnvironmentVariable(_passwordVar);

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            _logger.LogWarning("Environment variables {UsernameVar} or {PasswordVar} not set", _usernameVar, _passwordVar);
            return Task.FromResult<(string?, string?)?>(null);
        }

        _logger.LogDebug("Retrieved credentials from environment variables");
        return Task.FromResult<(string?, string?)?>((username, password));
    }
}

