using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests the fortifications that soak a hit in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the one case of the reference's <c>tacticalFortificationSoak.test.ts</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationSoakTests
{
    /// <summary>Soaks one hit on the controller and none on anyone else.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a fortified core cell absorbs one hit on the controller and none on anyone else".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The other side and a margin cell are not soaked, the controller's hit on the fortified cell is soaked once, and the report lists one lost fortification with none remaining.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCoreCellAbsorbsOneHitOnTheControllerAndNoneOnAnyoneElse()
    {
        var world = BattleWorld.Start();
        HexCell fortified = world.Core[0];
        HexCell margin = world.Cells.First(cell => !world.Core.Contains(cell));
        MatchState state = world.State with { FortifiedCells = world.State.FortifiedCells.SetItem(world.Hex, [fortified]) };
        BattleContext context = world.With() with { State = state };
        context = context with { Battle = context.Battle with { FortificationOwners = context.Battle.FortificationOwners.Add(fortified, world.Human) } };
        var soak = new FortificationSoak(context);

        Assert.Empty(soak.Reports());
        Assert.False(soak.Absorb(world.Ai, fortified));
        Assert.Contains(fortified, soak.State.FortifiedCells[world.Hex]);
        Assert.False(soak.Absorb(world.Human, margin));
        Assert.True(soak.Absorb(world.Human, fortified));
        Assert.DoesNotContain(fortified, soak.State.FortifiedCells[world.Hex]);
        Assert.False(soak.Battle.FortificationOwners.ContainsKey(fortified));
        Assert.False(soak.Absorb(world.Human, fortified));
        Assert.Equal([new FortificationReport(fortified, world.Human, 1, 0)], soak.Reports());
    }
}
