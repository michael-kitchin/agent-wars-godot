namespace AgentWars.Presentation.Battles;

/// <summary>Where the battle screen is in the life of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ready and Exit Battle follow it, so that one value decides both.</para>
/// <para>When to use: Set by the host of the battle screen as the battle opens, waits, plays, shows its result and closes.</para>
/// <para>Expected outcome: Exactly one value at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleStage
{
    /// <summary>The camera glides and the scene loads.</summary>
    Opening,

    /// <summary>A beat is on screen and the commanders plan the next one.</summary>
    Planning,

    /// <summary>A beat plays back.</summary>
    Playing,

    /// <summary>The result notice shows.</summary>
    Result,

    /// <summary>The battle is being closed.</summary>
    Closing,
}
