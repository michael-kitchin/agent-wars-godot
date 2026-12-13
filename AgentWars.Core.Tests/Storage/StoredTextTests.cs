using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Units;
using AgentWars.Core.Storage;
using AgentWars.Core.State;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the database text of every enum.</summary>
/// <remarks>
/// <para>Purpose: Proves each value has its own text that parses back, and that a new value without text fails.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredTextTests
{
    /// <summary>Checks that every value of an enum round-trips through its text, with a different text for each.</summary>
    /// <remarks>
    /// <para>Purpose: Loops over the enum, so a new value without text fails.</para>
    /// <para>When to use: Once for each stored enum.</para>
    /// <para>Expected outcome: Passes when each value comes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void RoundTrips<T>(Func<T, string?> of, Func<string?, T> parse, params T[] skipped)
        where T : struct, Enum
    {
        HashSet<string> seen = [];
        foreach (T value in Enum.GetValues<T>().Except(skipped))
        {
            string? text = of(value);
            Assert.Equal(value, parse(text));
            Assert.True(seen.Add(text ?? "null"), $"{typeof(T).Name}.{value} repeats a text.");
        }
    }

    /// <summary>Every enum round-trips over all of its values.</summary>
    /// <remarks>
    /// <para>Purpose: A value added without text fails here.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every value comes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryEnumValueRoundTrips()
    {
        RoundTrips<UnitType>(StoredText.Of, text => StoredText.ParseUnitType(text!));
        RoundTrips<QueueItem>(StoredText.Of, text => StoredText.ParseQueueItem(text!));
        RoundTrips<StandingOrderType>(StoredText.Of, text => StoredText.ParseOrderType(text!));
        RoundTrips<StandingOrderStatus>(StoredText.Of, text => StoredText.ParseOrderStatus(text!));
        RoundTrips<SeatOutReason>(StoredText.Of, text => StoredText.ParseOutReason(text!));
        RoundTrips<GameEndReason>(StoredText.Of, text => StoredText.ParseEndReason(text!));
        RoundTrips<VictoryRule>(StoredText.Of, text => StoredText.ParseVictoryRule(text!));
        RoundTrips<GameSize>(StoredText.Of, text => StoredText.ParseSize(text!));
        RoundTrips<SeatKind>(StoredText.Of, text => StoredText.ParseSeatKind(text!));
        RoundTrips<DoctrineChoice>(StoredText.Of, text => StoredText.ParseDoctrineChoice(text!));
        RoundTrips<Doctrine>(StoredText.Of, text => StoredText.ParseDoctrine(text!));
        RoundTrips<HireKind>(StoredText.Of, text => StoredText.ParseHireKind(text!));
        RoundTrips<QueuePauseReason>(StoredText.Of, text => StoredText.ParsePauseReason(text!));
        RoundTrips<HexRole>(StoredText.Of, StoredText.ParseRole);
        RoundTrips<TerrainKind>(StoredText.Of, text => StoredText.ParseTerrain(text!));
        RoundTrips<MatchPhase>(phase => StoredText.Of(phase), text => StoredText.ParsePhase(text!), MatchPhase.Ended);
        RoundTrips<BonusLevel>(level => StoredCombatText.Of(level), text => StoredCombatText.ParseBonusLevel(text!), BonusLevel.Off);
        RoundTrips<LossCause>(StoredCombatText.Of, text => StoredCombatText.ParseLossCause(text!));
        RoundTrips<StrikeTarget>(StoredCombatText.Of, text => StoredCombatText.ParseStrikeTarget(text!));
    }

    /// <summary>The reference's values are written.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the texts that the plan lists.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReferenceValuesAreWritten()
    {
        Assert.Equal("hold_fire", StoredText.Of(StandingOrderType.HoldFire));
        Assert.Equal("target_out_of_range", StoredText.Of(StandingOrderStatus.TargetOutOfRange));
        Assert.Equal("allCellsFortified", StoredText.Of(QueuePauseReason.AllCellsFortified));
        Assert.Equal("most_city_hexes_at_turn_limit", StoredText.Of(VictoryRule.MostCityHexesAtTurnLimit));
        Assert.Equal("resolution", StoredText.Of(MatchPhase.Resolving));
        Assert.Null(StoredText.Of(HexRole.None));
        Assert.Equal("neutral", StoredText.Of(Owner.Neutral));
        Assert.Equal("seat3", StoredText.Of(Owner.Of(new SeatId(3))));
    }

    /// <summary>The phase that has no text throws, and so does an unknown text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an unknown value is reported with the value.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An argument exception for the ended phase and a storage exception that names a bad text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnknownTextThrowsAndNamesTheValue()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StoredText.Of(MatchPhase.Ended));
        var exception = Assert.Throws<MatchStorageException>(() => StoredText.ParseUnitType("tank"));
        Assert.Contains("tank", exception.Message, StringComparison.Ordinal);
        Assert.Throws<MatchStorageException>(() => StoredText.ParseOwner("seat9"));
        Assert.Throws<MatchStorageException>(() => StoredText.ParseCell("zzz"));
        Assert.Throws<MatchStorageException>(() => StoredText.ParseUnit("x1-i1"));
    }

    /// <summary>Owners, cells and units round-trip.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the ID texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each value comes back equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IdsRoundTrip()
    {
        Assert.Equal(Owner.Neutral, StoredText.ParseOwner(StoredText.Of(Owner.Neutral)));
        var owner = Owner.Of(new SeatId(6));
        Assert.Equal(owner, StoredText.ParseOwner(StoredText.Of(owner)));
        var cell = HexCell.Parse("83391afffffffff");
        Assert.Equal(cell, StoredText.ParseCell(StoredText.Of(cell)));
        var unit = new UnitId(new SideCode(SeatKind.Ai, 2), UnitType.Missile, 12);
        Assert.Equal(unit, StoredText.ParseUnit(StoredText.Of(unit)));
    }
}
