using System.Collections.Immutable;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>Decides whether a lobby may start its match, and builds the start.</summary>
/// <remarks>
/// <para>Purpose: Holds the one rule for the start: every seat is an AI, closed, or held by a connected player with a home. A dedicated host may also start with empty human seats after a confirmation.</para>
/// <para>When to use: By the lobby for each state it sends and for each start request.</para>
/// <para>Expected outcome: A result of facts, and for a start that goes ahead the seats of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyStartCheck
{
    /// <summary>The fewest sides a match needs.</summary>
    private const int MinSides = 2;

    /// <summary>Checks the seats.</summary>
    /// <remarks>
    /// <para>Purpose: A start is blocked by an away player, a missing home, an empty seat on a host that has a player, or fewer than two sides.</para>
    /// <para>When to use: On each change of the lobby.</para>
    /// <para>Expected outcome: The reasons and whether the start may go ahead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats.</param>
    /// <param name="dedicated">Whether the host has no player of its own.</param>
    /// <param name="loaded">Whether the lobby is that of a saved match, whose homes are fixed and whose empty seats stay.</param>
    public static StartCheckResult Check(ImmutableArray<SeatView> seats, bool dedicated, bool loaded)
    {
        var reasons = ImmutableArray.CreateBuilder<StartReason>();
        var empty = ImmutableArray.CreateBuilder<int>();
        int sides = 0;
        bool blocked = false;
        foreach (SeatView seat in seats.Where(seat => seat.Kind != LobbySeatKind.Closed && !(seat.KnockedOut && seat.Holder is null)))
        {
            if (seat.Kind == LobbySeatKind.Ai)
            {
                sides++;
            }
            else if (seat.Holder is null)
            {
                empty.Add(seat.Number);
                reasons.Add(new StartReason(StartReasonCode.SeatEmpty, seat.Number, null));
                blocked |= !dedicated;
                sides += loaded ? 1 : 0;
            }
            else
            {
                sides++;
                if (!seat.Holder.Connected)
                {
                    reasons.Add(new StartReason(StartReasonCode.PlayerAway, seat.Number, seat.Holder.Name));
                    blocked = true;
                }
                else if (seat.HomeId is null && !loaded)
                {
                    reasons.Add(new StartReason(StartReasonCode.NeedsHome, seat.Number, seat.Holder.Name));
                    blocked = true;
                }
            }
        }

        if (sides < MinSides)
        {
            reasons.Add(new StartReason(StartReasonCode.NeedsTwoSides, 0, null));
            blocked = true;
        }

        return new StartCheckResult(reasons.ToImmutable(), !blocked, !blocked && dedicated && empty.Count > 0, empty.ToImmutable());
    }

    /// <summary>Builds the start from seats that passed the check.</summary>
    /// <remarks>
    /// <para>Purpose: A new match leaves out the closed and empty seats and moves the later ones up. A saved match keeps every seat.</para>
    /// <para>When to use: When the person in control starts a lobby that can start.</para>
    /// <para>Expected outcome: The seats of the match, each with its player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats.</param>
    /// <param name="mapId">The map.</param>
    /// <param name="settings">The options.</param>
    /// <param name="loaded">Whether the lobby is that of a saved match.</param>
    public static LobbyStart Build(ImmutableArray<SeatView> seats, string mapId, LobbySettings settings, bool loaded)
    {
        var chosen = ImmutableArray.CreateBuilder<LobbyStartSeat>();
        foreach (SeatView seat in seats)
        {
            bool isEmpty = seat.Kind == LobbySeatKind.Human && seat.Holder is null;
            if (seat.Kind == LobbySeatKind.Closed || (isEmpty && !loaded))
            {
                continue;
            }

            int number = loaded ? seat.Number : chosen.Count + 1;
            chosen.Add(new LobbyStartSeat { Original = seat.Number, Number = number, Kind = seat.Kind, HomeId = seat.HomeId, Name = seat.Holder?.Name ?? seat.FixedName, CommanderName = seat.CommanderName, Model = seat.Model, PlayerId = seat.Holder?.PlayerId, Empty = isEmpty, HandedToAi = seat.HandedToAi });
        }

        return new LobbyStart(mapId, chosen.ToImmutable(), settings, loaded);
    }
}
