namespace AgentWars.Host.Tests.Support;

/// <summary>Environment lookups for the runner's option tests.</summary>
/// <remarks>
/// <para>Purpose: <c>RunnerOptions.Parse</c> reads secrets through a lookup, and most option tests want an environment that holds none.</para>
/// <para>When to use: As the environment argument of <c>RunnerOptions.Parse</c> and the dedicated settings readers.</para>
/// <para>Expected outcome: Every name reads as unset.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RunnerEnvironment
{
    /// <summary>Reads a name from an environment that holds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a test from reading a key or a password from the machine that runs it.</para>
    /// <para>When to use: As a method group where a lookup is wanted.</para>
    /// <para>Expected outcome: Always null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name that is looked up.</param>
    public static string? None(string name) => null;
}
