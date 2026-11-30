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

    // PROC_PIDTBSDINFO and sizeof(struct proc_bsdinfo) of <sys/proc_info.h>.
    private const int ProcessBsdInfoFlavor = 3;
    private const int ProcessBsdInfoSize = 136;

    /// <summary>
    /// The start of <c language="text">struct proc_bsdinfo</c>, as far as the effective user ID of the process; the buffer has the full size the kernel expects.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = ProcessBsdInfoSize)]
    private struct ProcessBsdInfo
    {
        [FieldOffset(20)]
        public uint EffectiveUserId;
    }

    /// <summary>
    /// Returns whether the effective user of the process is the effective user of this app; any failure means <see langword="false"/>.
    /// </summary>
    public static bool IsOwnedByCurrentUser(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            int written = ProcessInfo(process.Id, ProcessBsdInfoFlavor, 0, out ProcessBsdInfo info, ProcessBsdInfoSize);

            return (written == ProcessBsdInfoSize) && (info.EffectiveUserId == GetEffectiveUserId());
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
