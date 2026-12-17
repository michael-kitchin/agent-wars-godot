using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the AI-only battle option and the choice of its hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the five cases of the reference's AI-only battle test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiOnlyBattlesTests
{
    /// <summary>Makes a row whose sides hold the given counts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>row</c> helper, with seats in place of its owner names.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A row with one side for each count, owned by seats 1, 2, 3 and so on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex's text.</param>
    /// <param name="counts">The sub-unit counts.</param>
    private static AiOnlyBattleRow Row(string hex, params int[] counts) =>
        new(hex, [.. counts.Select((count, index) => new AiOnlyBattleSide(Owner.Of(new SeatId(index + 1)), count))]);

    /// <summary>A request with no value or an unknown value stores balanced.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Balanced for null and an unknown name, and Random for random.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestWithNoOrAnUnknownValueIsBalanced()
    {
        Assert.Equal(AiOnlyBattles.Balanced, AiOnlyBattleModes.ForRequest(null));
        Assert.Equal(AiOnlyBattles.Balanced, AiOnlyBattleModes.ForRequest("closest"));
        Assert.Equal(AiOnlyBattles.Random, AiOnlyBattleModes.ForRequest("random"));
    }

    /// <summary>A missing or unknown stored value is none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case. The port's default for a new match is also None, which the settings give.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: None for null and an unknown name, Unbalanced for unbalanced, and a new match's settings hold None.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingOrUnknownStoredValueIsNone()
    {
        Assert.Equal(AiOnlyBattles.None, AiOnlyBattleModes.FromStored(null));
        Assert.Equal(AiOnlyBattles.None, AiOnlyBattleModes.FromStored("closest"));
        Assert.Equal(AiOnlyBattles.Unbalanced, AiOnlyBattleModes.FromStored("unbalanced"));
        Assert.Equal(AiOnlyBattles.None, BattleSettings.Off.AiOnly);
        Assert.Equal("Default", AiOnlyBattleModes.Label(AiOnlyBattles.Balanced));
    }

    /// <summary>Balanced picks the ratio closest to equal, then the smaller gap, then the hex's text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's four answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BalancedPicksTheMostEvenFight()
    {
        Assert.Equal("hex-near", AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, [Row("hex-far", 8, 16), Row("hex-near", 8, 8)]));
        Assert.Equal("hex-wide", AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, [Row("hex-wide", 100, 102), Row("hex-skew", 3, 5)]));
        Assert.Equal("hex-a", AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, [Row("hex-b", 10, 20), Row("hex-a", 6, 12)]));
        Assert.Equal("hex-a", AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, [Row("hex-b", 8, 8), Row("hex-a", 8, 8)]));
    }

    /// <summary>Unbalanced picks the least equal pair, and a hex with three sides counts by its pairs.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's three answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnbalancedPicksTheLeastEvenPair()
    {
        Assert.Equal("hex-skew", AiOnlyBattleChoice.Select(AiOnlyBattles.Unbalanced, 1, 4, [Row("hex-wide", 100, 102), Row("hex-skew", 3, 5)]));
        Assert.Equal("hex-three", AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, [Row("hex-three", 100, 100, 1), Row("hex-skew", 3, 5)]));
        Assert.Equal("hex-three", AiOnlyBattleChoice.Select(AiOnlyBattles.Unbalanced, 1, 4, [Row("hex-three", 100, 100, 1), Row("hex-skew", 3, 5)]));
    }

    /// <summary>None and an empty list offer no battle, and random stays on the seed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for None and for no rows, the same hex for the same seed and another hex for some other seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoneAndAnEmptyListOfferNoBattleAndRandomStaysOnTheSeed()
    {
        ImmutableArray<AiOnlyBattleRow> rows = [Row("hex-a", 8, 8), Row("hex-b", 3, 5), Row("hex-c", 1, 9)];
        Assert.Null(AiOnlyBattleChoice.Select(AiOnlyBattles.None, 1, 4, rows));
        Assert.Null(AiOnlyBattleChoice.Select(AiOnlyBattles.Balanced, 1, 4, []));
        string? first = AiOnlyBattleChoice.Select(AiOnlyBattles.Random, 7, 4, rows);
        Assert.Equal(first, AiOnlyBattleChoice.Select(AiOnlyBattles.Random, 7, 4, rows));
        Assert.Contains(new uint[] { 1, 2, 3, 4, 5, 6, 8, 9 }, seed => AiOnlyBattleChoice.Select(AiOnlyBattles.Random, seed, 4, rows) != first);
    }
}
