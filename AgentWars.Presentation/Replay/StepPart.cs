namespace AgentWars.Presentation.Replay;

/// <summary>One part of what the screen does on the way into a step.</summary>
/// <remarks>
/// <para>Purpose: A step can lead through a battle's last beat, a camera move, a turn and a beat, in that order.</para>
/// <para>When to use: In a <see cref="StepPlan"/>.</para>
/// <para>Expected outcome: A named part.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StepPart
{
    /// <summary>Animate the last beat of the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Its dice and movement have no picture after them.</para>
    /// <para>When to use: While playing.</para>
    /// <para>Expected outcome: The battle's scene shows the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PlayBattleEnd,

    /// <summary>Take the battle's scene away and return to the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The next part is on the world map or in another battle.</para>
    /// <para>When to use: When a battle is on screen.</para>
    /// <para>Expected outcome: The world map shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    LeaveBattle,

    /// <summary>Animate the turn before on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The turn's lead-in.</para>
    /// <para>When to use: While playing.</para>
    /// <para>Expected outcome: The map stands at the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PlayTurn,

    /// <summary>Move to a battle's hex and show its scene.</summary>
    /// <remarks>
    /// <para>Purpose: A beat of a battle that is not on screen.</para>
    /// <para>When to use: Before such a beat.</para>
    /// <para>Expected outcome: The battle's scene covers the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    EnterBattle,

    /// <summary>Animate the beat from the one before.</summary>
    /// <remarks>
    /// <para>Purpose: The next beat of the battle on screen.</para>
    /// <para>When to use: While playing.</para>
    /// <para>Expected outcome: The beat's dice and movement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PlayBeat,

    /// <summary>Draw the step.</summary>
    /// <remarks>
    /// <para>Purpose: Every plan ends here.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: The step's map or board shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Show,
}
