using System;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.App.Services.Presence;

/// <summary>
/// Builds the presence and its preview with the game's current texts and the settings (preset, templates, store button).
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed class PresenceService(ITranslationService translation, ISettingsService settings, TimeProvider timeProvider) : IPresenceService
#pragma warning restore CA1812
{
    private readonly ITranslationService _translation = translation;
    private readonly ISettingsService _settings = settings;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly long _startTimestamp = timeProvider.GetTimestamp();
    private readonly PresencePreview _preview = new();

    public bool TryBuild(in GameStateSnapshot snapshot, LanguageInfo language, out PresenceContent content)
    {
        ArgumentNullException.ThrowIfNull(language);

        AppSettings current = _settings.Current;
        PresencePreset preset = (PresetCatalog.TryParse(current.Preset, out PresencePreset parsed))
            ? parsed
            : PresencePreset.Career;

        PresenceOptions options = new()
        {
            Preset = preset,
            RotationStep = GetRotationStep(),
            Templates = current.Templates,
            ShowStoreButton = current.StoreButton,
            GameLanguageTexts = _translation.GameLanguageTexts
        };

        _preview.Remember(in snapshot);

        return PresenceBuilder.TryBuild(in snapshot, language.Culture, _translation.GameTexts, in options, out content);
    }

    public PresenceContent BuildPreview(LanguageInfo language, PresencePreset preset, PresenceTemplates templates, out bool usesExample)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(templates);

        PresenceOptions options = new()
        {
            Preset = preset,
            RotationStep = GetRotationStep(),
            Templates = templates,
            ShowStoreButton = _settings.Current.StoreButton,
            GameLanguageTexts = _translation.GameLanguageTexts
        };

        return _preview.Build(language.Culture, _translation.GameTexts, in options, out usesExample);
    }

    private long GetRotationStep()
        => _timeProvider.GetElapsedTime(_startTimestamp).Ticks / PresenceConstants.AlternatingInterval.Ticks;
}
