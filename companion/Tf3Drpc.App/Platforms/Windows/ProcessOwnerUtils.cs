using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Security.Principal;

using Microsoft.Win32.SafeHandles;

using Windows.Win32;
using Windows.Win32.Security;
using Windows.Win32.System.Threading;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Finds out on Windows whether a process belongs to the current user.
/// </summary>
internal static class ProcessOwnerUtils
{
    /// <summary>
    /// Returns whether the access token of the process belongs to the same user as this app's. Any failure, such as a process of another account that cannot be opened, means <see langword="false"/>.
    /// </summary>
    public static bool IsOwnedByCurrentUser(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            using SafeFileHandle processHandle = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, bInheritHandle: false, uint.CreateChecked(process.Id));

            if (processHandle.IsInvalid || !PInvoke.OpenProcessToken(processHandle, TOKEN_ACCESS_MASK.TOKEN_QUERY, out SafeFileHandle tokenHandle))
                return false;

            using (tokenHandle)
            {
                // The identity makes a copy of the handle, so both are closed.
#pragma warning disable S3869 // WindowsIdentity takes no SafeHandle, and the block around it keeps the handle open (2026-12-27)
                using WindowsIdentity owner = new(tokenHandle.DangerousGetHandle());
#pragma warning restore S3869
                using WindowsIdentity current = WindowsIdentity.GetCurrent();

                return (owner.User is SecurityIdentifier user) && (user == current.User);
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or ArgumentException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }
}
