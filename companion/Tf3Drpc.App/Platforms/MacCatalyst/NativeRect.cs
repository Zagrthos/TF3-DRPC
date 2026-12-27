using System.Runtime.InteropServices;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// A rectangle in screen points from the bottom left, as AppKit's <c language="text">NSRect</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeRect
{
    public double X { get; init; }

    public double Y { get; init; }

    public double Width { get; init; }

    public double Height { get; init; }
}
