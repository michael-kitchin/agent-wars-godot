namespace AgentWars.Presentation.Battles;

/// <summary>Decides whether a beat whose clock ran out still takes this client's drafted orders.</summary>
/// <remarks>
/// <para>Purpose: Playback over a live battle holds the screen, but the beat goes on, so the drafts must still go to the host.</para>
/// <para>When to use: When the host asks for the orders of a beat.</para>
/// <para>Expected outcome: The stage of the live battle decides, not what is on screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TimedDrafts
{
    /// <summary>Tells whether the drafts go to the host.</summary>
    /// <remarks>
    /// <para>Purpose: A beat that plays back, has ended or was already answered takes no orders.</para>
    /// <para>When to use: By the battle screen.</para>
    /// <para>Expected outcome: True only while the live battle waits for orders and none were sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="liveStage">The stage of the live battle, whether playback is on or not.</param>
    /// <param name="pressed">Whether orders were sent for the beat.</param>
    public static bool Sends(BattleStage liveStage, bool pressed) => liveStage == BattleStage.Planning && !pressed;
}
