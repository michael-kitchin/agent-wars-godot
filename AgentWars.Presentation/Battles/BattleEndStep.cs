namespace AgentWars.Presentation.Battles;

/// <summary>What the screen does when a battle has ended.</summary>
/// <remarks>
/// <para>Purpose: Names the three ways that a battle is left.</para>
/// <para>When to use: Returned by <see cref="BattleEndRules.For"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleEndStep
{
    /// <summary>Close the battle at once, with no notice.</summary>
    LeaveNow,

    /// <summary>Show the notice for a few seconds, and then close.</summary>
    TimedNotice,

    /// <summary>Show the notice until Ok is pressed.</summary>
    WaitForOk,
}
