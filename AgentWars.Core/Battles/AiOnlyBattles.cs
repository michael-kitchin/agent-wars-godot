namespace AgentWars.Core.Battles;

/// <summary>Which fights between two AI sides may become a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's four modes of <c>aiOnlyBattles.ts</c>. The reference's <c>selectAiOnlyBattle</c> chooses among the hexes where AI sides meet, and this value says how.</para>
/// <para>When to use: In the match settings and wherever the host chooses a battle for an observer.</para>
/// <para>Expected outcome: None means no AI-only battle is offered, Balanced picks the most even fight, Unbalanced the least even and Random one by the seed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AiOnlyBattles
{
    /// <summary>No AI-only battle is offered.</summary>
    /// <remarks>
    /// <para>Purpose: The port's default for a new match, which an observer changes on purpose, and the value of a stored match with no setting.</para>
    /// <para>When to use: As the default.</para>
    /// <para>Expected outcome: Nothing is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None = 0,

    /// <summary>The most even fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>balanced</c>, which its new match chooses.</para>
    /// <para>When to use: When the observer wants even fights.</para>
    /// <para>Expected outcome: The hex whose two largest sides are closest in size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Balanced = 1,

    /// <summary>The least even fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>unbalanced</c>.</para>
    /// <para>When to use: When the observer wants one-sided fights.</para>
    /// <para>Expected outcome: The hex with the least even pair of sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Unbalanced = 2,

    /// <summary>A hex chosen by the seed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>random</c>.</para>
    /// <para>When to use: When the observer wants any fight.</para>
    /// <para>Expected outcome: The same hex for the same seed and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Random = 3,
}
