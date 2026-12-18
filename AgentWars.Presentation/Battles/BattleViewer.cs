using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles;

/// <summary>Tells who a battle's viewer is to the two sides, and when the sides change.</summary>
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

    /// <summary>Tells whether a seat of the battle changed hands within a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends the same beat again when a party's seat goes to an AI commander, and it takes back the plans of the beat and a wish to leave. The screen must then give Ready and Exit Battle back.</para>
    /// <para>When to use: When a battle view arrives.</para>
    /// <para>Expected outcome: False for the first view, for a new beat, for another battle and for a cargo edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The view on screen, or null.</param>
    /// <param name="arrived">The view that arrived.</param>
    public static bool ChangedHands(BattleView? shown, BattleView arrived)
    {
        ArgumentNullException.ThrowIfNull(arrived);
        return shown is not null && shown.Id == arrived.Id && shown.Beat == arrived.Beat
            && (shown.Shape != arrived.Shape || shown.Lead != arrived.Lead || shown.Opposing != arrived.Opposing);
    }
}
