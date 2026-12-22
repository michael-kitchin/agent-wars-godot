namespace AgentWars.Core.State;

/// <summary>What a knocked-out human may watch.</summary>
/// <remarks>
/// <para>Purpose: Keeps the choice of the match's options for a player whose side has fallen.</para>
/// <para>When to use: In <see cref="HumanSettings.KnockedOutSee"/>.</para>
/// <para>Expected outcome: <see cref="OwnView"/> for a match that names none, which is what a knocked-out player saw before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum KnockedOutSee
{
    /// <summary>The player keeps the view of the fallen side.</summary>
    OwnView = 0,

    /// <summary>The player may watch every side.</summary>
    EverySide = 1,
}
