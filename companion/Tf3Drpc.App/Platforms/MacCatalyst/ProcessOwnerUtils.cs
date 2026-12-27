using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Finds out on macOS whether a process belongs to the current user.
/// </summary>
internal static partial class ProcessOwnerUtils
{
    private const string SystemLibrary = "/usr/lib/libSystem.dylib";

    /// <summary>
    /// The value of PROC_PIDTBSDINFO in <c language="text">sys/proc_info.h</c>.
    /// </summary>
    private const int ProcessBsdInfoFlavor = 3;

    /// <summary>
    /// Returns whether the effective user of the process is the effective user of this app. Any failure means <see langword="false"/>.
    /// </summary>
    public static bool IsOwnedByCurrentUser(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            int written = ProcessInfo(process.Id, ProcessBsdInfoFlavor, 0, out ProcessBsdInfo info, ProcessBsdInfo.Bytes);

            return (written == ProcessBsdInfo.Bytes) && (info.EffectiveUserId == GetEffectiveUserId());
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or EntryPointNotFoundException or DllNotFoundException)
        {
            return false;
        }
    }

    [LibraryImport(SystemLibrary, EntryPoint = "proc_pidinfo")]
    private static partial int ProcessInfo(int pid, int flavor, ulong argument, out ProcessBsdInfo buffer, int bufferSize);

    [LibraryImport(SystemLibrary, EntryPoint = "geteuid")]
    private static partial uint GetEffectiveUserId();
}
