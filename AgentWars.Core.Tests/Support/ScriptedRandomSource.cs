using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Support;

/// <summary>A random source that returns a fixed list of numbers and counts the draws.</summary>
/// <remarks>
/// <para>Purpose: Lets a test choose each roll and check how many were drawn.</para>
/// <para>When to use: In tests of turn resolution.</para>
/// <para>Expected outcome: The listed values in order, then the last one repeated.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="values">The numbers to return, each at least 0 and below 1.</param>
internal sealed class ScriptedRandomSource(params double[] values) : IRandomSource
{
    /// <summary>How many numbers have been drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves how many numbers a resolution used.</para>
    /// <para>When to use: After the code under test has run.</para>
    /// <para>Expected outcome: 0 at first, and one more for each draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Draws { get; private set; }

    /// <summary>Returns the next listed value, or the last one when the list is used up.</summary>
    /// <remarks>
    /// <para>Purpose: Implements the source for tests.</para>
    /// <para>When to use: Only the code under test calls it.</para>
    /// <para>Expected outcome: The scripted value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double NextDouble() => values[Math.Min(Draws++, values.Length - 1)];
}
