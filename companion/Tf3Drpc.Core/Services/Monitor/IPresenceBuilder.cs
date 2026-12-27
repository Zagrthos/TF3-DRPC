using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Builds the Discord presence from the game state.
/// </summary>
internal interface IPresenceBuilder
{
    /// <summary>
    /// Builds the presence, or returns <see langword="false"/> when it is cleared.
    /// </summary>
    public bool TryBuild(in GameStateSnapshot snapshot, LanguageInfo language, out PresenceContent content);
}
