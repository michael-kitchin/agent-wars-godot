using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the recorded agreement extracts read and hold only what the committed files may hold.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated extract, and keeps messages, terms and reasons out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 24 and 23 states, only the six named fields in a row, and the pacts of <c>opponent3</c> on turns 9 and 11.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedAgreementsFileTests
{
    /// <summary>The fields that an agreement row may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps numbers, terms, reasons and intents out of the extract.</para>
    /// <para>When to use: By <see cref="RowsHoldOnlyFactFields"/>.</para>
    /// <para>Expected outcome: The names that the extractor writes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] AgreementFields = ["kind", "seat", "counterpart", "startTurn", "endTurn", "status"];

    /// <summary>The number of states of each file.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case counts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 24 states for <c>fog-off</c> and 23 for <c>fog-on</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void FilesHoldTheirStates() =>
        Assert.Equal([24, 23], RecordedAgreements.MatchNames.Select(name => RecordedAgreements.States(name).Count));

    /// <summary>The fields of every row and state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a state names only its turn and a row only the six facts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The arguments hold only <c>turn</c>, and each row holds exactly the six fields.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void RowsHoldOnlyFactFields()
    {
        foreach (string name in RecordedAgreements.MatchNames)
        {
            foreach (GoldenCase state in RecordedAgreements.States(name))
            {
                Assert.Equal(["turn"], state.Args.EnumerateObject().Select(property => property.Name));
                foreach (JsonElement row in state.Answer.EnumerateArray())
                {
                    Assert.Equal(AgreementFields.Order(StringComparer.Ordinal), row.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
                }
            }
        }
    }

    /// <summary>The pacts of the third opponent in the match with fog.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the facts that the pact tests for campaigns, operations and postures rely on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: On turns 9 and 11, <c>opponent3</c> holds active non-aggression pacts with <c>opponent2</c> and <c>opponent4</c> that it recorded on turn 9.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheThirdOpponentHoldsTwoPacts()
    {
        foreach (int turn in new[] { 9, 11 })
        {
            string[] partners = [.. RecordedAgreements.AtConsultation("fog-on", turn).EnumerateArray()
                .Where(row => row.GetProperty("seat").GetString() == "opponent3"
                    && row.GetProperty("kind").GetString() == "non_aggression"
                    && row.GetProperty("status").GetString() == "active"
                    && row.GetProperty("startTurn").GetInt32() == 9)
                .Select(row => row.GetProperty("counterpart").GetString() ?? string.Empty)
                .Order(StringComparer.Ordinal)];
            Assert.Equal(["opponent2", "opponent4"], partners);
        }
    }
}
