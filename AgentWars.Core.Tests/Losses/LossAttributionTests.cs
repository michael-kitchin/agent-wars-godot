using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Losses;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Checks the blame for the units a turn lost.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's loss attribution tests.</para>
/// <para>When to use: In the unit test project.</para>
/// <para>Expected outcome: The tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LossAttributionTests
{
    /// <summary>Checks the blame for a direct fire loss.</summary>
    /// <remarks>
    /// <para>Purpose: A loss is blamed on the foreign units of its kill edge.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The victim's owner, the hex, the responsible owner and the killer unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KillEdgesBlameTheOtherSide()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(victim, one, here), LossFixture.Unit(killer, two, there)],
            Removed = [new RemovedUnit(victim, one, UnitType.Infantry, here)],
            DirectKills = [new KillEdge(victim, [killer])],
            Kills = [new KillEdge(victim, [killer])],
        };
        LostUnit lost = Attributed(facts).For(one).Ranged.Single();
        Assert.Equal(here, lost.Attribution?.LossHex);
        Assert.Equal([two], lost.Attribution?.Responsible);
        Assert.Equal([new LossKiller(killer, UnitType.Armor)], lost.Attribution?.Killers);
    }

    /// <summary>Checks that friendly units are dropped from the blame.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps only killers owned by another side.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: No killers and an unknown responsible side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KillersOfTheSameSideAreNotBlamed()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(victim, one, here), LossFixture.Unit(LossFixture.Id("a1-t1"), one, there)],
            Removed = [new RemovedUnit(victim, one, UnitType.Infantry, here)],
            DirectKills = [new KillEdge(victim, [LossFixture.Id("a1-t1")])],
            Kills = [new KillEdge(victim, [LossFixture.Id("a1-t1")])],
        };
        LossAttribution? attribution = Attributed(facts).For(one).Ranged.Single().Attribution;
        Assert.Null(attribution?.Responsible);
        Assert.Equal(0, attribution?.Killers.Length);
    }

    /// <summary>Checks the blame for cargo lost with its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reference blames whoever killed the carrier.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The cargo has the carrier's responsible owner and killer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoSharesTheBlameOfItsCarrier()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        UnitId ship = LossFixture.Id("a1-n1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(victim, one, here), LossFixture.Unit(ship, one, here), LossFixture.Unit(killer, two, there)],
            Removed = [new RemovedUnit(ship, one, UnitType.Naval, here), new RemovedUnit(victim, one, UnitType.Infantry, here)],
            DirectKills = [new KillEdge(ship, [killer])],
            Kills = [new KillEdge(ship, [killer])],
            CarrierByCargo = new Dictionary<UnitId, UnitId> { [victim] = ship },
        };
        LostUnit cargo = Attributed(facts).For(one).Other.Single();
        Assert.Equal([two], cargo.Attribution?.Responsible);
        Assert.Equal([new LossKiller(killer, UnitType.Armor)], cargo.Attribution?.Killers);
    }

    /// <summary>Checks the blame for an air unit whose base was lost.</summary>
    /// <remarks>
    /// <para>Purpose: The reference blames whoever took the hex.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The responsible owner is the new controller and there are no killers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostAirBaseIsBlamedOnTheNewController()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        UnitId plane = LossFixture.Id("a1-a1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(plane, one, here)],
            Removed = [new RemovedUnit(plane, one, UnitType.Air, here)],
            BaseLoss = [plane],
            Transitions = [new ControlTransition(here, two)],
        };
        LossAttribution? attribution = Attributed(facts).For(one).Other.Single().Attribution;
        Assert.Equal([two], attribution?.Responsible);
        Assert.Equal(0, attribution?.Killers.Length);
    }

    /// <summary>Checks a loss with no cause.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives the other group an empty list of owners.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: An empty responsible list, not an unknown one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnexplainedLossHasNobodyToBlame()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(victim, one, here)],
            Removed = [new RemovedUnit(victim, one, UnitType.Infantry, here)],
        };
        LossAttribution? attribution = Attributed(facts).For(one).Other.Single().Attribution;
        Assert.NotNull(attribution);
        Assert.True(attribution.Responsible is { IsEmpty: true });
        Assert.Equal(here, attribution.LossHex);
    }

    /// <summary>Checks the group of a lost striker.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts a striker that did not return in the return fire group and blames the defenders of the hex.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The striker is in return fire, blamed on the owner that held the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikerThatWasShotDownIsAReturnFireLoss()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        HexCell here = LossFixture.Cell("831f92fffffffff");
        HexCell there = LossFixture.Cell("831f93fffffffff");
        UnitId victim = LossFixture.Id("a1-i1");
        UnitId killer = LossFixture.Id("a2-t1");
        UnitId plane = LossFixture.Id("a1-a1");
        TurnLossFacts facts = new()
        {
            UnitsBefore = [LossFixture.Unit(plane, one, here), LossFixture.Unit(killer, two, there)],
            Removed = [new RemovedUnit(plane, one, UnitType.Air, there)],
            AirStrikeRemoved = [new RemovedUnit(plane, one, UnitType.Air, there)],
            StrikeMoves = [new StrikeMove(plane, one, UnitType.Air, there, false)],
        };
        TurnLossSummary summary = Attributed(facts);
        Assert.Single(summary.For(one).ReturnFire);
        Assert.Equal([two], summary.For(one).ReturnFire.Single().Attribution?.Responsible);
    }

    /// <summary>Sorts and attributes the losses of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Both steps of the loss notes in one call.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the turn.</param>
    private static TurnLossSummary Attributed(TurnLossFacts facts) => LossAttributor.Attribute(LossSummaryBuilder.Build(facts), facts);
}
