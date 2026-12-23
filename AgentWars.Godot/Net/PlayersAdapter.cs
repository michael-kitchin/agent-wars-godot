using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;

namespace AgentWars.Godot.Net;

/// <summary>Copies the host's players, pause and commander messages into the records of the Players tab.</summary>
/// <remarks>
/// <para>Purpose: Presentation cannot see the host's types, so this adapter copies fields and decides nothing.</para>
/// <para>When to use: When a players, pause or commander status update arrives, and for each new view.</para>
/// <para>Expected outcome: One record for each row, field for field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlayersAdapter
{
    /// <summary>Copies the rows of a players message.</summary>
    /// <remarks>
    /// <para>Purpose: The human rows of the feed.</para>
    /// <para>When to use: When <see cref="PlayersUpdate"/> arrives.</para>
    /// <para>Expected outcome: One record for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The message.</param>
    public static ImmutableArray<PlayersFeedHuman> Humans(PlayersUpdate update)
    {
        long now = Environment.TickCount64;
        return [.. update.Rows.Select(row => new PlayersFeedHuman(row.Seat.Number, row.Name, PresenceOf(row.Presence), row.StandIn, row.KnockedOut, row.RoundTripMilliseconds) { CanHandToAi = row.CanHandToAi, AwayStartedAtMilliseconds = now - row.AwayMilliseconds })];
    }

    /// <summary>Copies a pause message.</summary>
    /// <remarks>
    /// <para>Purpose: Who the match waits for, and whether this client may answer.</para>
    /// <para>When to use: When <see cref="PauseUpdate"/> arrives.</para>
    /// <para>Expected outcome: The same facts, with seats as numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The message.</param>
    public static PlayersFeedPause Pause(PauseUpdate update) =>
        new(update.Paused, [.. update.Seats.Select(seat => seat.Number)], update.QuestionOpen, update.CanAnswer) { Cause = CauseOf(update.Cause), ResumedAfterEmpty = update.ResumedAfterEmpty };

    /// <summary>Copies who is here, away or never came.</summary>
    /// <remarks>
    /// <para>Purpose: The seat chips and the Ready count tell people from the stand-in and from empty seats.</para>
    /// <para>When to use: When <see cref="PlayersUpdate"/> arrives.</para>
    /// <para>Expected outcome: The presence of each seat that a row names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The message.</param>
    public static ImmutableDictionary<int, SeatPresence> Presences(PlayersUpdate update) =>
        update.Rows.ToImmutableDictionary(row => row.Seat.Number, row => row.Presence switch
        {
            PlayerPresence.Away => SeatPresence.Away,
            PlayerPresence.Open => SeatPresence.Vacant,
            _ => SeatPresence.Present,
        });

    private static PauseCauseInput CauseOf(PauseCause cause) => cause switch
    {
        PauseCause.WaitingForSeats => PauseCauseInput.WaitingForSeats,
        PauseCause.NobodyConnected => PauseCauseInput.NobodyConnected,
        _ => PauseCauseInput.None,
    };

    /// <summary>Copies the commander rows of a status message.</summary>
    /// <remarks>
    /// <para>Purpose: What each commander cost, which everyone sees.</para>
    /// <para>When to use: When <see cref="CommanderStatusUpdate"/> arrives.</para>
    /// <para>Expected outcome: One record for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    public static ImmutableArray<PlayersFeedCommander> Commanders(ImmutableArray<CommanderStatusRow> rows)
    {
        long now = Environment.TickCount64;
        return rows.IsDefaultOrEmpty ? [] : [.. rows.Select(row => new PlayersFeedCommander(row.Seat.Number, row.Model, row.CostUsd, row.Consultations) { ConsultedAtMilliseconds = now - row.LastConsultAgoMilliseconds })];
    }

    /// <summary>Copies the seats of a view.</summary>
    /// <remarks>
    /// <para>Purpose: Which seats are AI, and what each side is called.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: One record for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, for the side names.</param>
    /// <param name="view">The view.</param>
    public static ImmutableArray<PlayersFeedSeat> Seats(GameMap map, MatchView view) =>
        [.. view.Seats.Select(seat => new PlayersFeedSeat(seat.Id.Number, seat.Kind == AgentWars.Core.Seats.SeatKind.Ai, SideNames.HomeOf(map, seat), seat.Nickname, seat.Knockout is not null, SideNames.Of(map, seat)))];

    private static LobbyPresenceInput PresenceOf(PlayerPresence presence) => presence switch
    {
        PlayerPresence.Away => LobbyPresenceInput.Away,
        PlayerPresence.Open => LobbyPresenceInput.Open,
        _ => LobbyPresenceInput.Connected,
    };
}
