using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Domain.Entities;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace IntegrityGuard.Infrastructure.Security;

public static class AgentFtpCredentialStore
{
    private const string KeyPath = @"SOFTWARE\YSAAI\IntegrityGuard\AgentFtpCredentials";
    private const uint ProtectedDacl = 0x80000004;

    public static string Binding(FtpConnectionProfile profile) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            profile.Id, profile.Host, profile.Port, profile.Username, profile.UseFtps, profile.ProtectedPassword
        })));

    [SupportedOSPlatform("windows")]
    public static void Save(Guid profileId, string binding, string password)
    {
        if (profileId == Guid.Empty || binding.Length != 64 || string.IsNullOrEmpty(password))
            throw new ArgumentException("Invalid FTP credential settings.");

        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using (machine.CreateSubKey(KeyPath, writable: true)) { }
        using var key = machine.OpenSubKey(KeyPath, RegistryKeyPermissionCheck.ReadWriteSubTree,
            RegistryRights.ChangePermissions | RegistryRights.SetValue)
            ?? throw new InvalidOperationException("Could not open the Agent FTP credential store.");
        var descriptor = new RawSecurityDescriptor("D:P(A;;KA;;;SY)(A;;KA;;;BA)");
        var security = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(security, 0);
        var error = RegSetKeySecurity(key.Handle, ProtectedDacl, security);
        if (error != 0) throw new Win32Exception(error);

        var secret = Encoding.UTF8.GetBytes(password);
        try
        {
            key.SetValue(profileId.ToString("N"),
                ProtectedData.Protect(secret, Convert.FromHexString(binding), DataProtectionScope.LocalMachine),
                RegistryValueKind.Binary);
        }
        finally { CryptographicOperations.ZeroMemory(secret); }
    }

    [SupportedOSPlatform("windows")]
    public static string Read(FtpConnectionProfile profile)
    {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = machine.OpenSubKey(KeyPath);
        if (key?.GetValue(profile.Id.ToString("N")) is not byte[] encrypted)
            throw CredentialRequired();
        try
        {
            var secret = ProtectedData.Unprotect(encrypted, Convert.FromHexString(Binding(profile)), DataProtectionScope.LocalMachine);
            try { return Encoding.UTF8.GetString(secret); }
            finally { CryptographicOperations.ZeroMemory(secret); }
        }
        catch (CryptographicException)
        {
            throw CredentialRequired();
        }
    }

    private static InvalidOperationException CredentialRequired() => new(
        "Save the FTP password for the Windows Agent on this PC. Open Settings → Sources, edit the FTP profile, re-enter the password, and select Save password for Windows Agent.");

    [DllImport("advapi32.dll", ExactSpelling = true)]
    private static extern int RegSetKeySecurity(SafeRegistryHandle key, uint securityInformation, byte[] securityDescriptor);
}
