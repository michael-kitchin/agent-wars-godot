using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests of the march estimate of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the three cases of the reference's <c>tacticalMarchEstimate</c> tests.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each estimate equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleMarchTests
{
    /// <summary>Crosses two plains cells with infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry has two points, so two plains cells take one beat.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Reachable this beat, two steps, one beat, a budget of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCrossesTwoPlainsCellsInOneBeat()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [infantry]);

        MarchEstimate estimate = BattleMarch.Estimate(view, infantry, line.Far);

        Assert.True(estimate.Reachable);
        Assert.True(estimate.ReachableThisBeat);
        Assert.Equal(2, estimate.PathStepCount);
        Assert.Equal(1, estimate.EstimatedBeats);
        Assert.Equal(2, estimate.Budget);
    }

    /// <summary>Lets only mountain-born armor stop on a mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain bonus lets armor enter one cell of its birth terrain that it could not enter, and the entry ends the beat.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The mountain-born tank stops on the middle cell in one beat, the plains-born tank cannot, and the far cell across it takes two beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyMountainBornArmorMayStopOnAMountainFromTheSameCell()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit mountainBorn = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near) with { Origin = BattleToolFixtures.Birth(world, TerrainKind.Mountain) };
        SubUnit plainsBorn = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, line.Near) with { Origin = BattleToolFixtures.Birth(world, TerrainKind.Plains) };
        BattleView view = BattleToolFixtures.ViewOf(world, [mountainBorn, plainsBorn], new Dictionary<AgentWars.Core.Geometry.HexCell, TerrainKind> { [line.Mid] = TerrainKind.Mountain }, battle => battle with { TerrainBonus = true });

        MarchEstimate stop = BattleMarch.Estimate(view, mountainBorn, line.Mid);
        MarchEstimate across = BattleMarch.Estimate(view, mountainBorn, line.Far, new MarchSet([line.Near, line.Mid, line.Far]));

        Assert.True(stop.ReachableThisBeat);
        Assert.Equal(1, stop.EstimatedBeats);
        Assert.False(BattleMarch.Estimate(view, plainsBorn, line.Mid).Reachable);
        Assert.False(across.ReachableThisBeat);
        Assert.Equal(2, across.EstimatedBeats);
    }

    /// <summary>Never marches air.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit has no march.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Not reachable and no beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirNeverMarches()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        SubUnit air = BattleWorld.Sub(world.Ai, UnitType.Air, 1, line.Near);
        BattleView view = BattleToolFixtures.ViewOf(world, [air]);

        MarchEstimate estimate = BattleMarch.Estimate(view, air, line.Far);

        Assert.False(estimate.Reachable);
        Assert.Equal(0, estimate.EstimatedBeats);
    }
}
