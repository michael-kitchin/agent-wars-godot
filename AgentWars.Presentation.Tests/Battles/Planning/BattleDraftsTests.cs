using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the drafts of a beat.</summary>
/// <remarks>
/// <para>Purpose: A unit keeps one order of each kind, an air order replaces another air order, and the sent orders hold no boarding and no exit.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleDraftsTests
{
    private static readonly SubUnitId Infantry = BattleSamples.Sub(1, UnitType.Infantry, 1, 1);
    private static readonly SubUnitId Air = BattleSamples.Sub(1, UnitType.Air, 2, 1);
    private static readonly HexCell Near = BattleSamples.Cells[1];
    private static readonly HexCell Far = BattleSamples.Cells[2];

    /// <summary>A second march or shot replaces the first.</summary>
    [Fact]
    public void ASecondMarchOrShotReplacesTheFirst()
    {
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(Infantry, Near)).With(new BeatMove(Infantry, Far)).With(new BeatFire(Infantry, Near)).With(new BeatFire(Infantry, Far));

        Assert.Equal(Far, Assert.Single(drafts.Moves).To);
        Assert.Equal(Far, Assert.Single(drafts.Ranged).Target);
        Assert.Equal(2, drafts.Count);
    }

    /// <summary>A strike, a drop and a ferry replace each other.</summary>
    [Fact]
    public void AStrikeADropAndAFerryReplaceEachOther()
    {
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatStrike(Air, Near, StrikeTarget.Units)).With(new BeatDrop(Air, Far));
        Assert.Empty(drafts.Strikes);
        Assert.Single(drafts.Drops);

        drafts = drafts.With(new BeatFerry(Air, Near));
        Assert.Empty(drafts.Drops);
        Assert.Single(drafts.Ferries);
        Assert.True(drafts.Has(Air));
    }

    /// <summary>The sent orders hold no boarding and never the exit flag.</summary>
    [Fact]
    public void TheSentOrdersHoldNoBoardingAndNoExit()
    {
        BeatOrders orders = BattleDrafts.Empty.With(new BeatMove(Infantry, Near)).ToBeatOrders();

        Assert.Empty(orders.Embarks);
        Assert.False(orders.ExitBattle);
        Assert.Single(orders.Moves);
    }

    /// <summary>After a beat only the rest of longer marches stays, and units that are gone lose their orders.</summary>
    [Fact]
    public void AfterABeatOnlyTheRestOfLongerMarchesStaysAndGoneUnitsLoseTheirOrders()
    {
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(Infantry, Near)).With(new BeatFire(Infantry, Far));

        BattleDrafts next = BattleDrafts.AfterBeat([new BeatMove(Infantry, Far)]);
        BattleDrafts pruned = drafts.Pruned(BattleSamples.View(1));

        Assert.Equal(Far, Assert.Single(next.Moves).To);
        Assert.Empty(next.Ranged);
        Assert.Equal(0, pruned.Count);
        Assert.Empty(drafts.WithoutMarches(new HashSet<SubUnitId> { Infantry }).Moves);
        Assert.Equal(0, drafts.Without(Infantry).Count);
    }
}
