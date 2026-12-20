namespace AgentWars.Core.Tests.Support;

/// <summary>The exported consultations whose Operation Options rows differ from Electron's on purpose.</summary>
/// <remarks>
/// <para>Purpose: Operation planning now counts only the enemy units in sight, so the numbers of some rows of the Operation Options table, and the objective they name, differ from Electron's. Only the listed consultations may have other rows, and each must differ. The rest of every such prompt is compared in full.</para>
/// <para>When to use: By <see cref="ElectronPrompt"/>, with the label "match turn N seat".</para>
/// <para>Expected outcome: True for the 23 consultations of europe and world, the 15 of concert and player, and the 6 of the battle match campaign.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OptionRowDifferences
{
    /// <summary>The heading of the table.</summary>
    /// <remarks>
    /// <para>Purpose: The line that opens the table's section in the third message.</para>
    /// <para>When to use: By the helpers that split the table.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Heading = "### Operation Options";

    private static readonly HashSet<string> Labels = new(StringComparer.Ordinal)
    {
        "europe turn 1 opponent", "europe turn 1 opponent2", "europe turn 1 opponent3", "europe turn 2 opponent", "europe turn 3 opponent", "europe turn 3 opponent2",
        "europe turn 5 opponent2", "europe turn 7 opponent3", "europe turn 8 opponent", "europe turn 9 opponent2", "europe turn 9 opponent3",
        "world turn 5 opponent", "world turn 5 opponent2", "world turn 6 opponent", "world turn 6 opponent2", "world turn 7 opponent2", "world turn 8 opponent3", "world turn 8 opponent4",
        "world turn 9 opponent", "world turn 9 opponent2", "world turn 9 opponent4", "world turn 10 opponent2", "world turn 10 opponent3",
        "concert turn 1 opponent", "concert turn 1 opponent2", "concert turn 1 opponent4", "concert turn 2 opponent2", "concert turn 2 opponent3", "concert turn 6 opponent", "concert turn 8 opponent4", "concert turn 11 opponent2", "concert turn 11 opponent3",
        "player turn 2 opponent", "player turn 3 opponent3", "player turn 4 opponent3", "player turn 7 opponent", "player turn 8 opponent2", "player turn 9 opponent3",
        "battle-match/campaign turn 1 opponent", "battle-match/campaign turn 1 opponent2", "battle-match/campaign turn 1 opponent4", "battle-match/campaign turn 2 opponent3", "battle-match/campaign turn 6 opponent", "battle-match/campaign turn 6 opponent4",
    };

    /// <summary>The labels of the listed consultations.</summary>
    /// <remarks>
    /// <para>Purpose: A test that compares the briefed rows as values asserts that exactly the listed consultations differ.</para>
    /// <para>When to use: By tests of the Operation Options table.</para>
    /// <para>Expected outcome: Every listed label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlySet<string> All => Labels;

    /// <summary>Tells whether the consultation may have other rows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the consultations that the comparison lets differ.</para>
    /// <para>When to use: By <see cref="ElectronPrompt.Message"/>.</para>
    /// <para>Expected outcome: True for a listed label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label, "match turn N seat". A battle match label starts with "battle-match/".</param>
    public static bool Applies(string label) => Labels.Contains(label);
}
