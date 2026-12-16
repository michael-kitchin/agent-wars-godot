namespace AgentWars.Core.Battles;

/// <summary>Why a battle ended.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>aiOnlyEndReason</c>, which it writes for AI-only battles. The port writes it for a battle between two humans too.</para>
/// <para>When to use: In <see cref="Battle.EndReason"/> and in the notice that a battle has ended.</para>
/// <para>Expected outcome: Null while a battle runs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleEndReason
{
    /// <summary>One side has no sub-unit left.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>elimination</c>.</para>
    /// <para>When to use: After a beat that wipes out one side.</para>
    /// <para>Expected outcome: The other side holds the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Elimination = 0,

    /// <summary>Both sides have no sub-unit left.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mutual</c>.</para>
    /// <para>When to use: After a beat that wipes out both sides.</para>
    /// <para>Expected outcome: Neither side holds the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Mutual = 1,

    /// <summary>The reference's <c>idle</c>, which it never writes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the value so that a stored or recorded reason reads whole.</para>
    /// <para>When to use: Never written.</para>
    /// <para>Expected outcome: None.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Idle = 2,

    /// <summary>Three beats passed with no shot and no move.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>quiet</c>.</para>
    /// <para>When to use: After the third quiet beat.</para>
    /// <para>Expected outcome: The battle ends and both sides keep their units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Quiet = 3,

    /// <summary>The commanders asked to leave.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>exit</c>.</para>
    /// <para>When to use: When both drafts of an AI-only battle set the exit, or a party leaves.</para>
    /// <para>Expected outcome: The battle ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Exit = 4,

    /// <summary>The beat limit was reached.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>beat_limit</c>.</para>
    /// <para>When to use: After the last allowed beat.</para>
    /// <para>Expected outcome: The battle ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BeatLimit = 5,
}
