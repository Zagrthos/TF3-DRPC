using System.Runtime.InteropServices;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// A point size, as AppKit's <c language="text">NSSize</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeSize
{
    public double Width { get; init; }

    public double Height { get; init; }
}
