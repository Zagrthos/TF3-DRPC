using System;

namespace Tf3Drpc.Core.Constants;

/// <summary>
/// Fixed values of the settings.
/// </summary>
internal static class SettingsConstants
{
    public const int MaxFileBytes = 1024 * 1024;

    /// <summary>
    /// Versions up to 0.1.1 saved the settings through a file with this ending after their name, and the take-over of their folder deletes a leftover of it.
    /// </summary>
    public const string TemporaryExtension = ".tmp";

    public const string LanguageKey = "language";
    public const string StoreButtonKey = "storeButton";
    public const string DefaultPreset = "career";
    public const string DefaultTheme = "system";

    /// <summary>
    /// The time without a further edit after which the templates are saved.
    /// </summary>
    public static readonly TimeSpan TemplateSaveDelay = TimeSpan.FromSeconds(1);
}
