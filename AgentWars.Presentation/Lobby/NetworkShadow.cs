using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Lobby;

/// <summary>Makes the solo screen's lobby model out of the state of a multiplayer lobby.</summary>
/// <remarks>
/// <para>Purpose: The host player's map choice, forces, game options and commander pop-over are the solo screen's parts, and they read a <see cref="LobbyModel"/>. This keeps one such model beside the multiplayer lobby, with a row for each seat and one more for the stand-in commander, so that those parts are reused and not written again.</para>
/// <para>When to use: After each lobby state that reaches the host player's client.</para>
/// <para>Expected outcome: The map, the rows and the options follow the lobby. The commander choices that the host player made are kept by row, which is the seat number less one, and the stand-in row comes last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class NetworkShadow
{
    /// <summary>Brings the model up to the lobby's state.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for how a lobby state maps onto the solo model.</para>
    /// <para>When to use: By the host's lobby screen.</para>
    /// <para>Expected outcome: A closed seat counts as a human row, which no part shows. A lobby with no setup keeps the model's options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The model so far, or null for the first state.</param>
    /// <param name="input">The lobby.</param>
    /// <param name="maps">The maps installed on this computer.</param>
    /// <param name="map">The lobby's map when it is installed here, else null.</param>
    public static LobbyModel Sync(LobbyModel? previous, LobbyInput input, ImmutableArray<MapSummary> maps, MapSummary? map)
    {
        ArgumentNullException.ThrowIfNull(input);
        ImmutableArray<LobbyRow> rows =
        [
            .. input.Seats.Select(seat => new LobbyRow(seat.Number, seat.Kind == LobbySeatKindInput.Ai ? SeatKind.Ai : SeatKind.Human, seat.HomeId)),
            new LobbyRow(input.Seats.Length + 1, SeatKind.Ai, null),
        ];
        LobbyModel model = previous ?? LobbyModel.Create(maps, map?.Id);
        return model with
        {
            Maps = maps,
            Map = map,
            Rows = rows,
            Options = input.Settings.Setup ?? model.Options,
        };
    }

    /// <summary>Gives the row of the stand-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in is set up with the same pop-over as an AI seat, on the row after the last seat.</para>
    /// <para>When to use: When the stand-in's button is built.</para>
    /// <para>Expected outcome: The number of seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public static int StandInRow(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Rows.Length - 1;
    }
}
