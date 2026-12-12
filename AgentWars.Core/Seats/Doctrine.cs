namespace AgentWars.Core.Seats;

/// <summary>The standing approach of an AI seat.</summary>
/// <remarks>
/// <para>Purpose: The three doctrines in the reference's order, which the random draw indexes.</para>
/// <para>When to use: On an AI seat.</para>
/// <para>Expected outcome: One doctrine for each AI seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum Doctrine
{
    /// <summary>Always attack.</summary>
    /// <remarks>
    /// <para>Purpose: The aggressive doctrine.</para>
    /// <para>When to use: When the seat's commander plans.</para>
    /// <para>Expected outcome: Aggressive play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Aggressive,

    /// <summary>Mix attack and defense.</summary>
    /// <remarks>
    /// <para>Purpose: The balanced doctrine.</para>
    /// <para>When to use: When the seat's commander plans.</para>
    /// <para>Expected outcome: Balanced play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Balanced,

    /// <summary>Avoid risk.</summary>
    /// <remarks>
    /// <para>Purpose: The cautious doctrine.</para>
    /// <para>When to use: When the seat's commander plans.</para>
    /// <para>Expected outcome: Cautious play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Cautious,
}
