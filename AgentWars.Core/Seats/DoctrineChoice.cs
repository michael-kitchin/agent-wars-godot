namespace AgentWars.Core.Seats;

/// <summary>What a player picks for an AI seat's doctrine.</summary>
/// <remarks>
/// <para>Purpose: Holds the three doctrines and the choice to have one drawn.</para>
/// <para>When to use: In a new match request.</para>
/// <para>Expected outcome: One choice for each AI seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DoctrineChoice
{
    /// <summary>Always attack.</summary>
    /// <remarks>
    /// <para>Purpose: The aggressive doctrine.</para>
    /// <para>When to use: When the player picks it.</para>
    /// <para>Expected outcome: Aggressive play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Aggressive,

    /// <summary>Mix attack and defense.</summary>
    /// <remarks>
    /// <para>Purpose: The balanced doctrine, which is the default.</para>
    /// <para>When to use: When the player picks it or nothing is chosen.</para>
    /// <para>Expected outcome: Balanced play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Balanced,

    /// <summary>Avoid risk.</summary>
    /// <remarks>
    /// <para>Purpose: The cautious doctrine.</para>
    /// <para>When to use: When the player picks it.</para>
    /// <para>Expected outcome: Cautious play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Cautious,

    /// <summary>Draw one of the three.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the match seed decide the doctrine, hidden until the match ends.</para>
    /// <para>When to use: When the player picks it.</para>
    /// <para>Expected outcome: A drawn doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Random,
}
