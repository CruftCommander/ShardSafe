using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using ShardSafe.Credentials;

namespace ShardSafe.Credentials;

/// <summary>
/// Retrieves credentials from Windows Credential Manager using P/Invoke.
/// </summary>
public class CredentialManagerProvider : ICredentialProvider
{
    private readonly string _credentialName;
    private readonly ILogger<CredentialManagerProvider> _logger;

    public CredentialManagerProvider(string credentialName, ILogger<CredentialManagerProvider> logger)
    {
        _credentialName = credentialName;
        _logger = logger;
    }

    public Task<(string? username, string? password)?> GetCredentialsAsync()
    {
        if (!OperatingSystem.IsWindows())
        {
            _logger.LogWarning("Credential Manager is Windows-only");
            return Task.FromResult<(string?, string?)?>(null);
        }

        try
        {
            var credential = ReadCredential(_credentialName);
            if (credential.HasValue)
            {
                _logger.LogDebug("Retrieved credentials from Credential Manager: {CredentialName}", _credentialName);
                return Task.FromResult(credential);
            }
            else
            {
                _logger.LogWarning("Credential not found in Credential Manager: {CredentialName}", _credentialName);
                return Task.FromResult<(string?, string?)?>(null);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading credentials from Credential Manager");
            return Task.FromResult<(string?, string?)?>(null);
        }
    }

    private (string? username, string? password)? ReadCredential(string target)
    {
        IntPtr pCredential = IntPtr.Zero;
        try
        {
            bool result = CredRead(target, 1, 0, out pCredential);
            if (!result)
            {
                return null;
            }

            var credential = Marshal.PtrToStructure<CredentialStructure>(pCredential);
            if (credential.UserName == IntPtr.Zero || credential.CredentialBlob == IntPtr.Zero)
            {
                return null;
            }

            var username = Marshal.PtrToStringUni(credential.UserName, (int)credential.UserNameSize);
            var password = Marshal.PtrToStringUni(credential.CredentialBlob, (int)credential.CredentialBlobSize);

            return (username, password);
        }
        finally
        {
            if (pCredential != IntPtr.Zero)
            {
                CredFree(pCredential);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CredentialStructure
    {
        public uint Flags;
        public uint Type;
        public IntPtr TargetName;
        public IntPtr Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public IntPtr UserName;
        public uint UserNameSize;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", EntryPoint = "CredFree", SetLastError = true)]
    private static extern bool CredFree(IntPtr credential);
}

