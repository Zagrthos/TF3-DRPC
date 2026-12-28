using System.Runtime.InteropServices;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The start of <c language="text">struct proc_bsdinfo</c>, as far as the effective user ID of the process. The buffer has the full size the kernel expects.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = Bytes)]
internal struct ProcessBsdInfo
{
    public const int Bytes = 136;

    [FieldOffset(20)]
    public uint EffectiveUserId;
}
