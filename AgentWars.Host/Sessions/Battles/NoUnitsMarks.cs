using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Marks on the status board the led seats that have no units left in their battle.</summary>
/// <remarks>
/// <para>Purpose: The reference skips the consultation of a battle whose roster has ended and tells the seat's tab "No units left in this battle." This keeps that fact on the board, apart from the consultation code.</para>
/// <para>When to use: One for a session's battle consultations, asked when a seat's consultation starts and when the battle's calls end.</para>
/// <para>Expected outcome: The board holds the flag for a seat while its battle is open and it has no unit that can act, and no flag afterwards.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="roster">The commanders, whose board is told.</param>
internal sealed class NoUnitsMarks(CommanderRoster roster)
{
    private readonly HashSet<SeatId> _marked = [];

    /// <summary>Notes whether a seat has any unit that can act in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A missile cannot act, so a seat with missiles only counts as having none, as the consultation's own check does.</para>
    /// <para>When to use: When a seat's consultation of a beat starts.</para>
    /// <para>Expected outcome: The board flag follows the answer, and the board is told only when the answer changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="seat">The seat.</param>
    public void Note(Battle battle, SeatId seat)
    {
        bool none = !battle.SubUnits.Any(unit => unit.Owner == Owner.Of(seat) && unit.Type != UnitType.Missile);
        if (none ? _marked.Add(seat) : _marked.Remove(seat))
        {
            roster.Board?.NoUnits(seat, none);
        }
    }

    /// <summary>Takes every flag away.</summary>
    /// <remarks>
    /// <para>Purpose: The battle is over, so no seat is short of units in it.</para>
    /// <para>When to use: When the battle's calls end.</para>
    /// <para>Expected outcome: No seat is marked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ClearAll()
    {
        foreach (SeatId seat in _marked)
        {
            roster.Board?.NoUnits(seat, false);
        }

        _marked.Clear();
    }
}
