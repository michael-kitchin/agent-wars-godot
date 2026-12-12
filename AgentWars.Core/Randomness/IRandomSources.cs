namespace AgentWars.Core.Randomness;

/// <summary>Opens the generators that game rules draw from.</summary>
/// <remarks>
/// <para>Purpose: Lets the host play with real generators and a test replay a recorded match with the same call order.</para>
/// <para>When to use: Pass one into every rule that needs random numbers, and call <see cref="Open"/> once for each stream.</para>
/// <para>Expected outcome: Each call gives a new generator for the stream.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IRandomSources
{
    /// <summary>Opens one generator.</summary>
    /// <remarks>
    /// <para>Contract: The returned source draws numbers in [0, 1) after the stream's skipped draws.</para>
    /// <para>When to use: Once when a rule starts a stream.</para>
    /// <para>Expected outcome: A generator for the stream.</para>
    /// </remarks>
    /// <param name="stream">The purpose, seed and skipped draws.</param>
    /// <exception cref="ArgumentException">The seed does not fit the purpose, or the skip count is negative.</exception>
    /// <exception cref="InvalidOperationException">A replay does not expect the stream.</exception>
    IRandomSource Open(RandomSequence stream);
}
