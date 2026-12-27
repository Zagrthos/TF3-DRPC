using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Services.Monitor;

namespace Tf3Drpc.Core.Services.Settings;

/// <summary>
/// The app's settings.
/// </summary>
internal interface ISettingsService : ISettingsSource
{
    /// <summary>
    /// Tells whether the data folder was writable when last probed. A save probes it again when it wasn't.
    /// </summary>
    public bool CanSave { get; }

    /// <summary>
    /// Tells whether the current settings could not be saved the last time. Changing any setting again retries.
    /// </summary>
    public bool LastSaveFailed { get; }

    /// <summary>
    /// Changes the language setting (<c language="text">game</c> or a language code) and saves it, also when it is unchanged but the last save failed. Unknown values are ignored.
    /// </summary>
    public bool SetLanguage(string language);

    /// <summary>
    /// Changes the preset of the presence and saves it, also when it is unchanged but the last save failed.
    /// </summary>
    public bool SetPreset(PresencePreset preset);

    /// <summary>
    /// Changes the theme of the settings window and saves it, also when it is unchanged but the last save failed.
    /// </summary>
    public bool SetTheme(ThemeMode theme);

    /// <summary>
    /// Changes the templates of the custom preset and saves them, also when they are unchanged but the last save failed. The templates are normalised first.
    /// </summary>
    public bool SetTemplates(PresenceTemplates templates);

    /// <summary>
    /// Switches the store button of the presence on or off and saves it, also when it is unchanged but the last save failed.
    /// </summary>
    public bool SetStoreButton(bool enabled);
}
