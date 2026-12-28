using Tf3Drpc.Core.Structs.Game;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Knows where the game's files are.
/// </summary>
internal interface IGamePathResolver
{
    /// <summary>
    /// Looks for the game's log, profile and folder. <paramref name="runningExecutablePath"/> is the path of the running game, if known.
    /// </summary>
    public GamePaths ResolveGamePaths(string? runningExecutablePath);
}
