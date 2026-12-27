using Tf3Drpc.Core.Models.Settings;

namespace Tf3Drpc.App.Messages.Settings;

/// <summary>
/// Message sent when a setting was changed.
/// </summary>
/// <param name="Settings">The settings after the change.</param>
internal sealed record class SettingsChangedMessage(AppSettings Settings);
