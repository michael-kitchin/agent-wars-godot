using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Lobby;

/// <summary>Makes the new-game screen's model of a shared lobby, for the map behind it.</summary>
/// <remarks>
/// <para>Purpose: The preview map paints each seat's home from a <see cref="LobbyModel"/>. A shared lobby has its own rows, so this builds a model that holds only what the preview reads: the map and one row for each open seat.</para>
/// <para>When to use: When the lobby of a host on another computer changes and the map behind it is shown.</para>
/// <para>Expected outcome: A model on the lobby's map, or null when that map is not installed here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LobbyPreviewRows
{
    /// <summary>Builds the model.</summary>
    /// <remarks>
    /// <para>Purpose: A closed seat holds no home, and a seat that has not picked one has none yet.</para>
    /// <para>When to use: After each lobby state.</para>
    /// <para>Expected outcome: One row for each seat that is not closed, in the lobby's order, with the seat's own number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The maps installed here.</param>
    /// <param name="mapId">The lobby's map.</param>
    /// <param name="seats">The lobby's seats.</param>
    public static LobbyModel? For(ImmutableArray<MapSummary> maps, string mapId, IEnumerable<LobbySeatInput> seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        MapSummary? map = maps.FirstOrDefault(candidate => string.Equals(candidate.Id, mapId, StringComparison.Ordinal));
        if (map is null)
        {
            return null;
        }

        ImmutableArray<LobbyRow> rows =
        [
            .. seats
                .Where(seat => seat.Kind != LobbySeatKindInput.Closed)
                .Select(seat => new LobbyRow(seat.Number, seat.Kind == LobbySeatKindInput.Ai ? SeatKind.Ai : SeatKind.Human, map.Homes.Any(home => string.Equals(home.Id, seat.HomeId, StringComparison.Ordinal)) ? seat.HomeId : null)),
        ];
        return LobbyModel.Create(maps, mapId) with { Rows = rows };
    }

    /// <summary>Words the map that is still loading behind a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: A large map takes seconds to load, and the right side of the screen must say why it is dark.</para>
    /// <para>When to use: When the preview reports the map it loads.</para>
    /// <para>Expected outcome: A sentence that names the map, or an empty text when nothing loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">The display name of the map that loads, or null.</param>
    public static string LoadingText(string? loading) => string.IsNullOrEmpty(loading) ? string.Empty : "Loading " + loading + "\u2026";
}
