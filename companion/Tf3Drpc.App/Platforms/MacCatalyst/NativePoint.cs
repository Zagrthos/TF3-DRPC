using System.Runtime.InteropServices;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// A point, as AppKit's <c language="text">NSPoint</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativePoint
{
    public double X { get; init; }

    public double Y { get; init; }
}
