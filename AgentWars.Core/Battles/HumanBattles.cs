namespace AgentWars.Core.Battles;

/// <summary>Whether a human may fight a tactical battle, and against whom.</summary>
/// <remarks>
/// <para>Purpose: The port's own option for several humans. The reference offers a battle only to its one human, against anyone. This value says who may be offered one.</para>
/// <para>When to use: In the match settings, and whenever the host decides to offer a battle or accept a start.</para>
/// <para>Expected outcome: The host's and the console's default is Off, and the client starts a match with a human seat with human against AI.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HumanBattles
{
    /// <summary>No human is offered a battle, and none may start one.</summary>
    /// <remarks>
    /// <para>Purpose: The default, which leaves every hosted match as it is without battles.</para>
    /// <para>When to use: As the default.</para>
    /// <para>Expected outcome: Every contested hex resolves with strategic dice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Off = 0,

    /// <summary>A human may fight an AI seat or Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own rule, for a human with exactly one other owner on the hex.</para>
    /// <para>When to use: When the host wants the reference's battles.</para>
    /// <para>Expected outcome: A hex with a human and one AI seat or Neutral is offered to that human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HumanAgainstAi = 1,

    /// <summary>A human may fight any other single owner, humans included.</summary>
    /// <remarks>
    /// <para>Purpose: The port's extension for several humans.</para>
    /// <para>When to use: When the host wants every battle to be playable.</para>
    /// <para>Expected outcome: A hex with a human and one other owner is offered, whatever that owner is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Every = 2,
}
