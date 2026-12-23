namespace AgentWars.Host.Tests.Support;

/// <summary>Names the topologies that a session test runs on, and makes them.</summary>
/// <remarks>
/// <para>Purpose: Many session tests run once in process and once over a socket, and each used to carry its own copy of the two names and of the switch that makes the topology.</para>
/// <para>When to use: In a theory's <c>MemberData</c> source, and where the test builds its harness.</para>
/// <para>Expected outcome: The names <c>inProcess</c> and <c>socket</c>, and a new topology for a name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TestTopologies
{
    /// <summary>Gets the topology names that a theory runs on.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every session theory the same two cases.</para>
    /// <para>When to use: As the body of a class's <c>Topologies</c> member data.</para>
    /// <para>Expected outcome: <c>inProcess</c> and <c>socket</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Names => ["inProcess", "socket"];

    /// <summary>Makes the topology that a name stands for.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a theory's name into a topology the harness can use.</para>
    /// <para>When to use: When a test builds its harness.</para>
    /// <para>Expected outcome: A new socket topology (or the one the factory makes) for <c>socket</c>, and a new in-process topology for any other name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name from <see cref="Names"/>.</param>
    /// <param name="socket">Makes the topology for <c>socket</c> when a test needs another kind than <see cref="SocketTopology"/>.</param>
    public static ITestTopology Of(string name, Func<ITestTopology>? socket = null) =>
        name == "socket" ? (socket?.Invoke() ?? new SocketTopology()) : new InProcessTopology();
}
