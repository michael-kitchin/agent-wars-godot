using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the recorded operation extracts read and hold only what the committed files may hold.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated extract, and proves that the units that went aboard belong to a stored operation.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 14 and 13 turns, 48 units newly aboard, and only the named operation fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedOperationsFileTests
{
    /// <summary>The fields that an operation row may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps postures, agreements and campaign targets out of the extract.</para>
    /// <para>When to use: By <see cref="OperationsHoldOnlyFactFields"/>.</para>
    /// <para>Expected outcome: The names that the extractor writes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] OperationFields =
    [
        "id", "method", "purpose", "phase", "source", "objective", "muster", "landing", "units", "carriers",
        "launchedTurn", "phaseTurn", "minGroundUnits", "sailWatch", "landingRepicked",
    ];

    /// <summary>The number of turns of each file.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case counts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 14 turns for <c>fog-off</c> and 13 for <c>fog-on</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void FilesHoldTheirTurns() =>
        Assert.Equal([14, 13], RecordedOperations.MatchNames.Select(name => RecordedOperations.Turns(name).Count));

    /// <summary>The units that went aboard during a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that every unit that is newly aboard after a turn belongs to an operation stored before or after it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 48 newly aboard units over both files, each named by an operation.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryUnitThatWentAboardBelongsToAnOperation()
    {
        int aboard = 0;
        foreach (string name in RecordedOperations.MatchNames)
        {
            foreach (GoldenCase turn in RecordedOperations.Turns(name))
            {
                HashSet<string> before = Cargo(turn.Answer.GetProperty("cargoBefore"));
                HashSet<string> members = [.. Members(turn.Answer.GetProperty("before")), .. Members(turn.Answer.GetProperty("after"))];
                foreach (string unit in Cargo(turn.Answer.GetProperty("cargoAfter")).Where(unit => !before.Contains(unit)))
                {
                    aboard++;
                    Assert.Contains(unit, members);
                }
            }
        }

        Assert.Equal(48, aboard);
    }

    /// <summary>The fields of the operation rows.</summary>
    /// <remarks>
    /// <para>Purpose: Guards what the committed extract may hold.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every operation row has exactly the fields of <see cref="OperationFields"/>, and each turn has the six result fields.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OperationsHoldOnlyFactFields()
    {
        foreach (string name in RecordedOperations.MatchNames)
        {
            foreach (GoldenCase turn in RecordedOperations.Turns(name))
            {
                Assert.Equal(["after", "before", "cargoAfter", "cargoBefore", "ordersAfter", "ordersBefore"],
                    turn.Answer.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
                foreach (JsonElement operation in Operations(turn.Answer.GetProperty("before")).Concat(Operations(turn.Answer.GetProperty("after"))))
                {
                    Assert.Equal(OperationFields.Order(StringComparer.Ordinal), operation.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
                }
            }
        }
    }

    /// <summary>Lists the operations of a stored set.</summary>
    /// <remarks>
    /// <para>Purpose: Flattens the pairs of a seat and its operations.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: Every operation row, in stored order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The <c>before</c> or <c>after</c> field.</param>
    private static IEnumerable<JsonElement> Operations(JsonElement stored) =>
        stored.EnumerateArray().SelectMany(seat => seat[1].EnumerateArray());

    /// <summary>Lists the units and ships that the operations name.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the set that a unit that went aboard must belong to.</para>
    /// <para>When to use: By <see cref="EveryUnitThatWentAboardBelongsToAnOperation"/>.</para>
    /// <para>Expected outcome: Every unit ID and carrier ID of the stored operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The <c>before</c> or <c>after</c> field.</param>
    private static IEnumerable<string> Members(JsonElement stored) => Operations(stored)
        .SelectMany(operation => operation.GetProperty("units").EnumerateArray().Concat(operation.GetProperty("carriers").EnumerateArray()))
        .Select(id => id.GetString() ?? string.Empty);

    /// <summary>Lists the units that are aboard a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the first element of each cargo pair.</para>
    /// <para>When to use: By <see cref="EveryUnitThatWentAboardBelongsToAnOperation"/>.</para>
    /// <para>Expected outcome: The set of units aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargo">The <c>cargoBefore</c> or <c>cargoAfter</c> field.</param>
    private static HashSet<string> Cargo(JsonElement cargo) => [.. cargo.EnumerateArray().Select(pair => pair[0].GetString() ?? string.Empty)];
}
