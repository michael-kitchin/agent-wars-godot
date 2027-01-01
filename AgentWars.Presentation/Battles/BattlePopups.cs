namespace AgentWars.Presentation.Battles;

/// <summary>Decides when a battle opens no popup.</summary>
/// <remarks>
/// <para>Purpose: The world map takes no click while a turn plays back or waits on others, and a battle matches it.</para>
/// <para>When to use: Each frame during a battle.</para>
/// <para>Expected outcome: A popup may open only while the live beat stands still and the player has not sent Ready.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattlePopups
{
    /// <summary>Tells whether a click opens no popup now.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the players and the watchers of a battle.</para>
    /// <para>When to use: Each frame during a battle.</para>
    /// <para>Expected outcome: True while a beat plays back, while the replay of the beats is on, and after a party's Ready until the next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playing">Whether a beat plays back.</param>
    /// <param name="replaying">Whether the replay of the beats shows a past beat.</param>
    /// <param name="waiting">Whether the viewer is a party that sent Ready for the beat on screen.</param>
    public static bool Held(bool playing, bool replaying, bool waiting) => playing || replaying || waiting;
}
