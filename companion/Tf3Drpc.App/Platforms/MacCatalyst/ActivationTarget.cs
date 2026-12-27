using System.Diagnostics.CodeAnalysis;

using Foundation;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The Objective-C target of the distributed notification and of the reopen Apple event.
/// </summary>
[Register("Tf3DrpcActivationTarget")]
internal sealed class ActivationTarget(MacSingleInstanceService owner) : NSObject
{
    public const string NotifyAction = "showSettings:";
    public const string ReopenAction = "handleReopen:withReplyEvent:";

    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "The selector has this argument, which the target ignores.")]
    [Export(NotifyAction)]
    public void ShowSettings(NSNotification notification)
        => owner.RaiseActivationRequested();

    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "The selector has these arguments, which the target ignores.")]
    [Export(ReopenAction)]
    public void HandleReopen(NSObject eventDescriptor, NSObject replyEvent)
        => owner.RaiseActivationRequested();
}
