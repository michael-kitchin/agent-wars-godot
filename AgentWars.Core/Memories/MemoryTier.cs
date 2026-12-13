namespace AgentWars.Core.Memories;

/// <summary>How long a note of a commander is kept.</summary>
/// <remarks>
/// <para>Purpose: Separates the notes that a commander keeps for one stretch of turns from the few it keeps for the whole match.</para>
/// <para>When to use: When a note is stored or counted against its limit.</para>
/// <para>Expected outcome: One of the two tiers, which the match file stores as <c>stored</c> and <c>persistent</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MemoryTier
{
    /// <summary>A note that may expire or recur.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where a note that may expire or recur</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Stored,

    /// <summary>A note that stays for the whole match and counts against a separate limit.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where a note that stays for the whole match and counts against a separate limit</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Persistent,
}
