using System.Globalization;
using System.Threading;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Presence;

/// <summary>
/// Builds a preview of the presence from the last status seen, or from an example when there was none yet.
/// </summary>
internal sealed class PresencePreview
{
    /// <summary>
    /// The first status line of docs/400-reference/log-samples/session.log.
    /// </summary>
    private static readonly ModStatus ExampleStatus = new()
    {
        Version = 1,
        SaveName = "Archipelago2",
        IsMapEditor = false,
        IsSandbox = false,
        IsTycoon = false,
        Year = 1905,
        Month = 9,
        Day = 30,
        Speedup = 4,
        Rank = 2,
        Experience = 2673,
        Balance = 14422756,
        InfiniteMoney = false,
        Loan = 0,
        PassengersTransported = 3466,
        CargoTransported = 9424,
        CompanyTotalAssets = 55956242,
        CompanyDebt = 0,
        CompanyRailVehicles = 0,
        CompanyTrams = 54,
        CompanyRoadVehicles = 20,
        CompanyAircrafts = 0,
        CompanyShips = 44,
        CompanyNumberOfLines = 44,
        CompanyTotalStations = 74,
        Climate = "::/climates/tropical/tropical.clima",
        Economy = "::/economy/tropic.eco"
    };

    /// <summary>
    /// The monitor loop writes it and the UI thread reads it.
    /// </summary>
    private ModStatus? _status;

    /// <summary>
    /// Keeps the status of a snapshot. A snapshot without status (the main menu, for example) leaves the last one in place.
    /// </summary>
    public void Remember(in GameStateSnapshot snapshot)
    {
        ModStatus? status = snapshot.Status;

        if (status is not null)
            Volatile.Write(ref _status, status);
    }

    /// <summary>
    /// Builds the presence while playing, without pause and timer.
    /// </summary>
    /// <param name="culture">The culture of the texts and numbers.</param>
    /// <param name="gameTexts">The game's own texts.</param>
    /// <param name="options">The preset, rotation step and templates.</param>
    /// <param name="usesExample">Tells whether no status was seen yet, so that the example values were used.</param>
    public PresenceContent Build(CultureInfo culture, GameTexts gameTexts, in PresenceOptions options, out bool usesExample)
    {
        ModStatus? remembered = Volatile.Read(ref _status);
        usesExample = remembered is null;
        GameStateSnapshot snapshot = new() { State = GameState.Playing, Status = remembered ?? ExampleStatus };

        _ = PresenceBuilder.TryBuild(in snapshot, culture, gameTexts, in options, out PresenceContent content);

        return content;
    }
}
