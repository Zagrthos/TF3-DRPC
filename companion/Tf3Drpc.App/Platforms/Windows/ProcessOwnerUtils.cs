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
    private const int TokenUserClass = 1;

    // TOKEN_USER is a SID_AND_ATTRIBUTES followed by the SID; 256 bytes hold the largest SID (68 bytes) with room to spare.
    private const int TokenUserBufferBytes = 256;

    /// <summary>
    /// Returns whether the access token of the process belongs to the same user as this app's; any failure, such as a process of another account that cannot be opened, means <see langword="false"/>.
    /// </summary>
    public static bool IsOwnedByCurrentUser(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            using SafeProcessHandle processHandle = OpenProcess(ProcessQueryLimitedInformation, inheritHandle: false, (uint)process.Id);

            if (processHandle.IsInvalid || !OpenProcessToken(processHandle, TokenQuery, out SafeAccessTokenHandle tokenHandle))
                return false;

            using (tokenHandle)
            {
                SecurityIdentifier? owner = ReadTokenUser(tokenHandle);
                using WindowsIdentity current = WindowsIdentity.GetCurrent();

                return (owner is not null) && (current.User is SecurityIdentifier user) && owner.Equals(user);
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or ArgumentException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    private static SecurityIdentifier? ReadTokenUser(SafeAccessTokenHandle tokenHandle)
    {
        nint buffer = Marshal.AllocHGlobal(TokenUserBufferBytes);

        try
        {
            if (!GetTokenInformation(tokenHandle, TokenUserClass, buffer, TokenUserBufferBytes, out _))
                return null;

            // The first field of TOKEN_USER points to the SID inside the same buffer.
            nint sid = Marshal.ReadIntPtr(buffer);

            return (sid == 0) ? null : new SecurityIdentifier(sid);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial SafeProcessHandle OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("advapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(SafeProcessHandle processHandle, uint desiredAccess, out SafeAccessTokenHandle tokenHandle);

    [LibraryImport("advapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(SafeAccessTokenHandle tokenHandle, int informationClass, nint information, uint informationLength, out uint returnLength);
}
