using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>Makes what a lobby starts with.</summary>
/// <remarks>
/// <para>Purpose: Builds the content of the lobby of a saved match, whose map, options, homes and seats are fixed, and the settings that the lobby shows for a new one.</para>
/// <para>When to use: When the host opens a lobby for a match that was loaded.</para>
/// <para>Expected outcome: A content, or a refusal with one sentence when the match is over.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyContents
{
    /// <summary>Makes the content for a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: The players take the human seats of a match that was played before. Active ones are open to anyone, knocked-out ones may be claimed but are not needed, and nothing else can change.</para>
    /// <para>When to use: When a lobby is opened for a loaded match.</para>
    /// <para>Expected outcome: A content with every seat and its home fixed.</para>
    /// <para>Exceptions: <see cref="LobbyRefusedException"/> when the match has ended.</para>
    /// </remarks>
    /// <param name="state">The saved match.</param>
    /// <param name="map">The summary of its map.</param>
    /// <param name="dedicated">Whether the host has no player of its own.</param>
    public static LobbyContent ForLoaded(MatchState state, MapSummary map, bool dedicated)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        if (state.Phase == MatchPhase.Ended)
        {
            throw new LobbyRefusedException(LobbyRefusedException.FinishedMatch);
        }

        ImmutableArray<LobbySeatSpec> seats = [.. state.Seats.Select(seat => new LobbySeatSpec
        {
            Kind = seat.Kind == SeatKind.Human ? LobbySeatKind.Human : LobbySeatKind.Ai,
            FixedName = seat.Kind == SeatKind.Human ? seat.Nickname : null,
            FixedHome = seat.Home.Id,
            CommanderName = seat.Nickname ?? "Commander",
            Model = seat.Commander?.ModelId,
            KnockedOut = !seat.IsActive,
            Home = seat.Home.Id,
        })];
        return new LobbyContent(map, seats, SettingsOf(state.Settings), dedicated, true);
    }

    /// <summary>Reads the options that a lobby shows from the settings of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby shows the options that matter for several humans.</para>
    /// <para>When to use: By the lobby of a loaded match, and by a host that opens a lobby for a new one.</para>
    /// <para>Expected outcome: The options, as they stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The match settings.</param>
    public static LobbySettings SettingsOf(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new LobbySettings(settings.Humans.TurnTimerMinutes, settings.Humans.PlayerDrops, settings.Humans.PauseOnDisconnect, settings.Humans.KnockedOutSee, settings.Battles.HumanBeatLimit, settings.Battles.WithHumans)
        {
            KnockedOutMayMessage = settings.Diplomacy.KnockedOutMayMessage,
            RevealDirectMessages = settings.Diplomacy.RevealDirectMessages,
            Setup = LobbyGameSetup.Of(settings),
        };
    }
}
