namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the extracts of the two recorded matches in <c>reference/recordings</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests the strategic facts of two global matches of four AI sides that the reference recorded in full detail.</para>
/// <para>When to use: Call <see cref="FogOff"/> or <see cref="FogOn"/> once in a test class.</para>
/// <para>Expected outcome: One <see cref="RecordedTurn"/> for each resolved turn, in turn order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordedMatches
{
    /// <summary>The shared reader for the <c>RecordedMatches</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedMatches");

    /// <summary>Reads the match with fog of war off.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 14 resolved turns without intel or views.</para>
    /// <para>When to use: At the start of a recorded turn test.</para>
    /// <para>Expected outcome: 14 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedTurn> FogOff() => Read("fog-off");

    /// <summary>Reads the match with fog of war on.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 13 resolved turns with each seat's intel and view.</para>
    /// <para>When to use: At the start of a recorded fog test.</para>
    /// <para>Expected outcome: 13 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedTurn> FogOn() => Read("fog-on");

    /// <summary>Reads one extract and wraps each case.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each turn the match it belongs to.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The turns in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The manifest name of the extract.</param>
    private static List<RecordedTurn> Read(string name)
    {
        List<RecordedTurn> turns = [];
        foreach (GoldenCase entry in Files.Read(name))
        {
            turns.Add(new RecordedTurn(entry, turns.Count == 0 ? null : turns[^1]));
        }

        return turns;
    }
}
