using Tf3Drpc.Core.Models.Settings;

namespace Tf3Drpc.Core.Messages.Settings;

/// <summary>
/// Message sent when a setting was changed.
/// </summary>
internal sealed record class SettingsChangedMessage
{
    /// <summary>
    /// The settings after the change.
    /// </summary>
    public required AppSettings Settings { get; init; }
}
