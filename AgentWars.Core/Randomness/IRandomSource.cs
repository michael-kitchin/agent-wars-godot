namespace AgentWars.Core.Randomness;

/// <summary>The host's one source of random numbers for game outcomes.</summary>
/// <remarks>
/// <para>Contract: Every roll that decides a game outcome draws from this interface, in a fixed order, so a seed replays a match.</para>
/// <para>When to use: Implement it for a seeded generator or a scripted test double.</para>
/// <para>Expected outcome: Each call returns the next number in the sequence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IRandomSource
{
    /// <summary>Draws the next number.</summary>
    /// <remarks>
    /// <para>Contract: The result is at least 0 and below 1.</para>
    /// <para>When to use: Once for each roll the rules call for.</para>
    /// <para>Expected outcome: The next value of the sequence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    double NextDouble();
}
