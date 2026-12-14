using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests how the table of operation candidates is arranged, ported from the reference's candidate tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the menu split between land, sea and air rows.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationCandidatesTests
{
    /// <summary>Air rows keep their reserved places and sea rows take the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the menu row split.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two land rows, one sea row and two air rows fill the five places in that order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheMenuKeepsRoomForAirRows()
    {
        ImmutableArray<OperationCandidate> rows = OperationCandidates.MenuRows(
            [Row(OperationChoiceMethod.Land, 1), Row(OperationChoiceMethod.Land, 2), Row(OperationChoiceMethod.Land, 3)],
            [Row(OperationChoiceMethod.Sea, 4), Row(OperationChoiceMethod.Sea, 5), Row(OperationChoiceMethod.Sea, 6)],
            [Row(OperationChoiceMethod.Air, 7), Row(OperationChoiceMethod.Air, 8), Row(OperationChoiceMethod.Air, 9)]);

        Assert.Equal(
            [OperationChoiceMethod.Land, OperationChoiceMethod.Land, OperationChoiceMethod.Sea, OperationChoiceMethod.Air, OperationChoiceMethod.Air, OperationChoiceMethod.Air],
            rows.Select(row => row.Method));
    }

    /// <summary>Sea rows fill the table when no air row exists.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the menu limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Five rows at most.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void SeaRowsFillTheTableWithoutAir() =>
        Assert.Equal(5, OperationCandidates.MenuRows([], [.. Enumerable.Range(1, 8).Select(index => Row(OperationChoiceMethod.Sea, index))], []).Length);

    /// <summary>Makes a candidate row of a method.</summary>
    /// <remarks>
    /// <para>Purpose: The menu cases only need rows to count and order, not real ones.</para>
    /// <para>When to use: Called to fill the lists that go into the menu.</para>
    /// <para>Expected outcome: A row on one hex whose ETA is the seed, so rows can be told apart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="method">The row's method.</param>
    /// <param name="seed">A number that sets the row's turns.</param>
    private static OperationCandidate Row(OperationChoiceMethod method, int seed)
    {
        HexCell cell = HexCell.Parse("831f9dfffffffff");
        return new OperationCandidate
        {
            Method = method,
            Objective = cell,
            Muster = cell,
            Landing = cell,
            Units = [],
            Carriers = [],
            EtaTurns = seed,
            UrbanCells = 1,
            InEnemyHome = false,
            KnownFortifiedCount = 0,
            Defenders = 0,
            Reinforcers = 0,
            Clear = true,
        };
    }
}
