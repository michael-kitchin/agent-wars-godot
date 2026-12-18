using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles;

/// <summary>Tells whether a viewer only watches a battle.</summary>
/// <remarks>
/// <para>Purpose: A person who plays a seat that is not in the battle sees two AI sides fight. The beats play by themselves, and the host refuses Ready and Exit Battle from a seat that is no party, so the screen must not offer them.</para>
/// <para>When to use: By the battle screen, for Ready, Exit Battle and the automatic next beat.</para>
/// <para>Expected outcome: True only for a viewer that is neither an observer nor one of the two parties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleViewer
{
    /// <summary>Tells whether the viewer only watches.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Each frame of a battle.</para>
    /// <para>Expected outcome: False for an observer, for a party, and when there is no battle to ask about.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether the client observes.</param>
    /// <param name="viewer">The seat that the client plays, or null.</param>
    /// <param name="battle">The battle on screen, or null.</param>
    public static bool Watches(bool observing, SeatId? viewer, BattleView? battle) =>
        !observing && battle is not null && viewer is { } seat && battle.Lead.Seat != seat && battle.Opposing.Seat != seat;
}
