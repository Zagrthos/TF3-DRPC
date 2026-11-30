using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;

using Microsoft.Win32.SafeHandles;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Finds out on Windows whether a process belongs to the current user.
/// </summary>
internal static partial class ProcessOwnerUtils
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;

    /// <summary>
    /// Returns whether the access token of the process belongs to the same user as this app's; any failure, such as a process of another account that cannot be opened, means <see langword="false"/>.
    /// </summary>
    public static bool IsOwnedByCurrentUser(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            nint rawProcess = OpenProcess(ProcessQueryLimitedInformation, inheritHandle: false, (uint)process.Id);

            if (rawProcess == 0)
                return false;

            using SafeProcessHandle processHandle = new(rawProcess, ownsHandle: true);

            if (!OpenProcessToken(processHandle.DangerousGetHandle(), TokenQuery, out nint rawToken))
                return false;

            using SafeAccessTokenHandle tokenHandle = new(rawToken);
            using WindowsIdentity owner = new(tokenHandle.DangerousGetHandle());
            using WindowsIdentity current = WindowsIdentity.GetCurrent();
            SecurityIdentifier? ownerSid = owner.User;
            SecurityIdentifier? currentSid = current.User;

            return (ownerSid is not null) && (currentSid is not null) && ownerSid.Equals(currentSid);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or ArgumentException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint processHandle, uint desiredAccess, out nint tokenHandle);
}
