using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Decides whether a human may start a battle on a hex during planning.</summary>
/// <remarks>
/// <para>Purpose: The reference lets a human enter any contested hex it can see. This port keeps the user's battle options: battles with humans off refuse every entry, human-against-AI refuses another human, and each human fights one battle in a turn, whichever way the battle began.</para>
/// <para>When to use: By <see cref="BattleRequests"/>, before the battle is placed.</para>
/// <para>Expected outcome: A pure check of the state. It places nothing and draws nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlanningEntry
{
    /// <summary>The refusal when the match's options allow no battle with humans.</summary>
    public const string Off = "Tactical battles with human sides are off in this match.";

    /// <summary>The refusal when the other side of the hex may not be fought by a human.</summary>
    public const string NotOffered = "The side on this hex cannot be fought with the match's battle options.";

    /// <summary>The refusal when the human has already fought a battle this turn.</summary>
    public const string AlreadyFought = "You have already fought a tactical battle this turn.";

    /// <summary>The refusal when the seat is no human seat.</summary>
    public const string NotHuman = "Only a human side starts a tactical battle.";

    /// <summary>Gives the reason a human may not start a battle on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: One place for every check the planning entry makes before the placement.</para>
    /// <para>When to use: When a start request arrives.</para>
    /// <para>Expected outcome: The refusal text, or null when the hex may be entered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The human seat.</param>
    /// <param name="hex">The hex to enter.</param>
    public static string? Refusal(GameMap map, MatchState state, SeatId seat, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        HumanBattles allowed = state.Settings.Battles.WithHumans;
        if (!state.IsHuman(Owner.Of(seat)))
        {
            return NotHuman;
        }

        if (allowed == HumanBattles.Off)
        {
            return Off;
        }

        if (state.FoughtThisTurn.Contains(seat))
        {
            return AlreadyFought;
        }

        SeatPerspective view = SeatPerspective.For(map, state, seat);
        if (!view.Explored.Contains(hex) && !view.Visible.Contains(hex))
        {
            return BattleStart.UnknownHex;
        }

        Owner[] owners = [.. state.Units.Where(unit => unit.Cell == hex).Select(unit => unit.Owner).Distinct()];
        if (owners.Length != 2 || !owners.Contains(Owner.Of(seat)))
        {
            return BattleStart.NotContested;
        }

        Owner other = owners.First(owner => owner != Owner.Of(seat));
        return allowed == HumanBattles.Every || !state.IsHuman(other) ? null : NotOffered;
    }
}
