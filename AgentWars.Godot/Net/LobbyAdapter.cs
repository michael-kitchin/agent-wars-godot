using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Net;

/// <summary>Copies the host's lobby messages and the list of recent games into the Presentation records of the screens.</summary>
/// <remarks>
/// <para>Purpose: Presentation cannot see the host's types, so this adapter copies fields and decides nothing. Every flag that enables a control comes out of the Presentation models.</para>
/// <para>When to use: When a lobby message arrives, and when the join screen lists its recent games.</para>
/// <para>Expected outcome: One record for each message or entry, field for field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyAdapter
{
    /// <summary>Copies a lobby state and the names the screen holds beside it.</summary>
    /// <remarks>
    /// <para>Purpose: The model takes the seats and settings in its own records, with the home names and chat lines beside them.</para>
    /// <para>When to use: On the main thread, when a lobby state is read or a chat line arrives.</para>
    /// <para>Expected outcome: The lobby input of the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The host's state.</param>
    /// <param name="map">The lobby's map as installed here, or null when it is not installed.</param>
    /// <param name="chat">The chat lines read so far.</param>
    public static LobbyInput Input(LobbyStateUpdate state, MapSummary? map, IEnumerable<LobbyChatLine> chat)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(chat);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (HomeSummary home in map?.Homes ?? [])
        {
            names[home.Id] = home.DisplayName;
        }

        LobbySettings set = state.Settings;
        return new LobbyInput(
            map?.DisplayName ?? state.MapId,
            [.. state.Seats.Select(Seat)],
            new LobbySettingsInput(set.TurnTimerMinutes, set.PlayerDrops, set.PauseOnDisconnect, set.KnockedOutSee, set.HumanBeatLimit, set.Battles, set.KnockedOutMayMessage, set.RevealDirectMessages, LobbySetupMap.ToOptions(set.Setup)),
            state.HostOpen,
            [.. state.StartWaits.Select(wait => new LobbyWaitInput(WaitOf(wait.Code), wait.Seat, wait.Name))],
            state.CanStart,
            state.StartNeedsConfirmation,
            state.YouControl,
            state.YouHost,
            state.Dedicated,
            state.Loaded,
            state.YourSeat,
            names,
            [.. chat.Select(line => new LobbyChatLineInput(line.From, line.Text))],
            map?.MaxSides ?? 0);
    }

    /// <summary>Copies the recent games of this computer.</summary>
    /// <remarks>
    /// <para>Purpose: The join screen lists them with Rejoin or Join.</para>
    /// <para>When to use: When the join screen opens and after a sign-in.</para>
    /// <para>Expected outcome: One input for each entry, in the list's order, with only whether a token is held and never the token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="games">The entries of the list.</param>
    public static IReadOnlyList<RecentGameInput> Recent(IReadOnlyList<RecentGame> games)
    {
        ArgumentNullException.ThrowIfNull(games);
        return [.. games.Select(game => new RecentGameInput(game.Host, game.Port, game.Name, game.LastUsed, game.HasToken))];
    }

    /// <summary>Copies one seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own record in the Presentation project.</para>
    /// <para>When to use: By <see cref="Input"/>.</para>
    /// <para>Expected outcome: The same fields, with the kind and the presence turned into the Presentation values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The host's seat.</param>
    private static LobbySeatInput Seat(LobbySeat seat) => new(
        seat.Number,
        seat.Kind switch
        {
            LobbySeatKind.Ai => LobbySeatKindInput.Ai,
            LobbySeatKind.Closed => LobbySeatKindInput.Closed,
            _ => LobbySeatKindInput.Human,
        },
        seat.PlayerName,
        seat.Presence switch
        {
            PlayerPresence.Away => LobbyPresenceInput.Away,
            PlayerPresence.Open => LobbyPresenceInput.Open,
            _ => LobbyPresenceInput.Connected,
        },
        seat.HomeId,
        seat.CommanderName,
        seat.Model,
        seat.NameFixed,
        seat.HomeFixed,
        seat.KnockedOut,
        seat.PlayedBy);

    /// <summary>Names the waiting reason that a code stands for.</summary>
    /// <remarks>
    /// <para>Purpose: The same four reasons on both sides.</para>
    /// <para>When to use: By <see cref="Input"/>.</para>
    /// <para>Expected outcome: The matching kind. An unknown code reads as two sides needed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The host's code.</param>
    private static WaitingKind WaitOf(StartReasonCode code) => code switch
    {
        StartReasonCode.SeatEmpty => WaitingKind.SeatEmpty,
        StartReasonCode.PlayerAway => WaitingKind.PlayerAway,
        StartReasonCode.NeedsHome => WaitingKind.NeedsHome,
        _ => WaitingKind.NeedsTwoSides,
    };
}
