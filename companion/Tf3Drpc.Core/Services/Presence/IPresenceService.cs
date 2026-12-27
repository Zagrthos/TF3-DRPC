using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Presence;

/// <summary>
/// Builds the Discord presence from the game state.
/// </summary>
internal interface IPresenceService : IPresenceBuilder
{
    /// <summary>
    /// Builds a preview of the presence while playing, from the last status seen or from example values.
    /// </summary>
    /// <param name="language">The language of the texts.</param>
    /// <param name="preset">The preset to preview.</param>
    /// <param name="templates">The templates of the custom preset.</param>
    /// <param name="usesExample">Tells whether example values were used because no status was seen yet.</param>
    public PresenceContent BuildPreview(LanguageInfo language, PresencePreset preset, PresenceTemplates templates, out bool usesExample);
}
