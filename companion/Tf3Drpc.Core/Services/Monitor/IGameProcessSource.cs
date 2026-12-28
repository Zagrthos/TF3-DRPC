using Tf3Drpc.Core.Structs.Game;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Checks whether the game runs.
/// </summary>
internal interface IGameProcessSource
{
    /// <summary>
    /// Looks for the game process.
    /// </summary>
    public GameProcessInfo Check();
}
