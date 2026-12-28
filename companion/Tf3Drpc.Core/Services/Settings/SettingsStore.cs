using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Extensions.General;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Serialization.General;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.Core.Services.Settings;

/// <summary>
/// Loads and saves the settings file.
/// </summary>
internal static class SettingsStore
{
    private static readonly JsonSourceGenContext IndentedContext = new
    (
        new JsonSerializerOptions()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true
        }
    );

    /// <summary>
    /// Loads the settings. A missing, empty, broken or unreadable file gives the defaults.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The file is small and local, and the first window needs the settings (2026-12-27).")]
    public static AppSettings Load(string path)
    {
        try
        {
            FileInfo info = new(path);

            if (!info.Exists || (info.Length is 0) || (info.Length is > SettingsConstants.MaxFileBytes))
                return new AppSettings();

            string json = File.ReadAllText(path);
            AppSettings? settings = JsonSerializer.Deserialize(json, JsonSourceGenContext.Default.AppSettings);

            return Normalize(settings);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return new AppSettings();
        }
    }

    /// <summary>
    /// Returns whether the file holds settings of the app, which wrote the language and the store button in every version. A file that cannot be read throws.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The file is small and local, and the take-over has to end before the app uses its data folder (2026-12-28).")]
    public static bool IsSettingsFile(string path)
    {
        if (new FileInfo(path).Length is > SettingsConstants.MaxFileBytes)
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return (root.ValueKind is JsonValueKind.Object)
                && root.TryGetProperty(SettingsConstants.LanguageKey, out _)
                && root.TryGetProperty(SettingsConstants.StoreButtonKey, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Saves the settings through a temporary file. <see langword="false"/> means the file could not be written.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The file is small and local, and the caller shows at once whether it was saved (2026-12-27).")]
    public static bool TrySave(string path, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string temporaryPath = path + SettingsConstants.TemporaryExtension;

        try
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            using (FileStream stream = new(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, Normalize(settings), IndentedContext.AppSettings);

                // The rename can otherwise reach the disk before the content, and a loss of power then leaves an empty file.
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);

            return true;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            TryDelete(temporaryPath);

            return false;
        }
    }

    private static AppSettings Normalize(AppSettings? settings)
    {
        if (settings is null)
            return new AppSettings();

        bool languageValid = LanguageCatalog.IsValidSetting(settings.Language);
        bool presetValid = PresencePreset.TryParseSetting(settings.Preset, out _);
        bool themeValid = ThemeMode.TryParseSetting(settings.Theme, out _);
        PresenceTemplates templates = NormalizeTemplates(settings.Templates);
        bool templatesValid = ReferenceEquals(templates, settings.Templates);

        if (languageValid && presetValid && themeValid && templatesValid)
            return settings;

        return settings with
        {
            Language = (languageValid) ? settings.Language : LanguageConstants.GameSetting,
            Preset = (presetValid) ? settings.Preset : SettingsConstants.DefaultPreset,
            Theme = (themeValid) ? settings.Theme : SettingsConstants.DefaultTheme,
            Templates = templates
        };
    }

    /// <summary>
    /// Returns the templates themselves when they are valid, and otherwise a copy with defaults for missing fields and cut texts.
    /// </summary>
    public static PresenceTemplates NormalizeTemplates(PresenceTemplates? templates)
    {
        if (templates is null)
            return new PresenceTemplates();

        // A null field comes from JSON null. The converter keeps the defaults for other wrong types.
        string details = CutTemplate(templates.Details) ?? PresenceConstants.DefaultDetailsTemplate;
        string state = CutTemplate(templates.State) ?? PresenceConstants.DefaultStateTemplate;
        string hover = CutTemplate(templates.Hover) ?? DiscordConstants.LargeImageText;

        if (string.Equals(details, templates.Details, StringComparison.Ordinal)
            && string.Equals(state, templates.State, StringComparison.Ordinal)
            && string.Equals(hover, templates.Hover, StringComparison.Ordinal))
        {
            return templates;
        }

        return new PresenceTemplates() { Details = details, State = state, Hover = hover };
    }

    private static string? CutTemplate(string? template)
        => (template is null) ? null : TextUtils.CutToLength(template, PresenceConstants.MaxTemplateLength);

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            // The temporary file stays behind. The next save overwrites it.
        }
    }

    private static bool IsExpected(Exception exception)
        => exception is IOException or UnauthorizedAccessException or SecurityException or JsonException or ArgumentException or NotSupportedException;
}
