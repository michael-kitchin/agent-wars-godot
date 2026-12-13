using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the operation extracts of the two recorded matches in <c>reference/recordings/operations</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests the operations, standing orders and cargo around each recorded turn, with no prompt, reply or plan text.</para>
/// <para>When to use: Call <see cref="Turns"/> once in a test class.</para>
/// <para>Expected outcome: One case for each resolved turn. Argument <c>turn</c> is the turn number. The answer has <c>before</c> and <c>after</c> (stored operations by seat), <c>ordersBefore</c> and <c>ordersAfter</c> (standing orders of the units that an operation uses), and <c>cargoBefore</c> and <c>cargoAfter</c> (pairs of a unit and its ship).</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest.</para>
/// </remarks>
public static class RecordedOperations
{
    /// <summary>The names of the two recorded matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run over both files.</para>
    /// <para>When to use: In a theory or a loop.</para>
    /// <para>Expected outcome: <c>fog-off</c> and <c>fog-on</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> MatchNames { get; } = ["fog-off", "fog-on"];

    /// <summary>The shared reader for the <c>RecordedOperations</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By <see cref="Turns"/>.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedOperations");

    /// <summary>Reads the turns of one recorded match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the operations stored before and after each turn.</para>
    /// <para>When to use: At the start of an operation test.</para>
    /// <para>Expected outcome: 14 cases for <c>fog-off</c> and 13 for <c>fog-on</c>.</para>
    /// </remarks>
    /// <param name="match">One of the <see cref="MatchNames"/>.</param>
    /// <exception cref="KeyNotFoundException">The name is not a recorded match.</exception>
    public static IReadOnlyList<GoldenCase> Turns(string match) => Files.Read(match);
}
