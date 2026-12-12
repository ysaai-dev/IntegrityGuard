using System.Security.AccessControl;
using System.Security.Principal;

namespace IntegrityGuard.Infrastructure.Licensing;

/// <summary>
/// Copies the signed key to ProgramData so the Agent, running as LocalSystem, can read it.
/// The Agent prepares the directory ACL. A failed copy does not undo a saved user activation.
/// </summary>
public static class SharedLicensePublisher
{
    public static void EnsureDirectory()
    {
        if (!OperatingSystem.IsWindows()) return;
        Directory.CreateDirectory(LicenseFileLocations.SharedLicenseDirectory);
        try
        {
            var info = new DirectoryInfo(LicenseFileLocations.SharedLicenseDirectory);
            var acl = info.GetAccessControl();
            var users = new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null);
            acl.AddAccessRule(new FileSystemAccessRule(
                users,
                FileSystemRights.Modify,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            foreach (var sid in new[]
            {
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)
            })
            {
                acl.AddAccessRule(new FileSystemAccessRule(
                    sid,
                    FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None,
                    AccessControlType.Allow));
            }
            info.SetAccessControl(acl);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    public static bool TryPublish(string licenseText)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(licenseText) || licenseText.Length > 64 * 1024)
            return false;
        var path = LicenseFileLocations.SharedLicensePath;
        var temporary = path + ".tmp";
        try
        {
            EnsureDirectory();
            File.WriteAllText(temporary, licenseText);
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
