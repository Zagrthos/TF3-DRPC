using System.Runtime.InteropServices;

using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Structs.Game;

namespace Tf3Drpc.Core.Structs.Monitor;

/// <summary>
/// What the app currently knows: the game state, the Discord connection, the language and the presence texts.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct AppStatus
{
    /// <summary>
    /// The game state.
    /// </summary>
    public GameStateSnapshot Game { get; init; }

    /// <summary>
    /// Whether a connection to Discord exists.
    /// </summary>
    public bool DiscordConnected { get; init; }

    /// <summary>
    /// The language the app uses.
    /// </summary>
    public required LanguageInfo Language { get; init; }

    /// <summary>
    /// The first line of the shown presence, or null when none is shown.
    /// </summary>
    public string? PresenceDetails { get; init; }

    /// <summary>
    /// The second line of the shown presence, or null when it has none.
    /// </summary>
    public string? PresenceState { get; init; }
}
