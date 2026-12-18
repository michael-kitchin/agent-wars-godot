using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Tells whether the client plays a party of the battle on screen.</summary>
/// <remarks>
/// <para>Purpose: A seat can change hands during a battle, so no screen may decide once at the opening whether the player gives orders. Every screen asks this function with the newest view.</para>
/// <para>When to use: Each time a battle's view is shown, and by every rule that differs for a party and a watcher.</para>
/// <para>Expected outcome: True only for a client that does not observe and whose seat leads or opposes in the view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleParty
{
    /// <summary>Tells whether the viewer is a party of the battle.</summary>
    /// <param name="view">The newest view of the battle.</param>
    /// <param name="viewer">The seat the client holds, or null.</param>
    /// <param name="observing">Whether the client observes.</param>
    public static bool Of(BattleView view, SeatId? viewer, bool observing)
    {
        ArgumentNullException.ThrowIfNull(view);
        return !observing && viewer is { } seat && (view.Lead.Seat == seat || view.Opposing.Seat == seat);
    }
}
