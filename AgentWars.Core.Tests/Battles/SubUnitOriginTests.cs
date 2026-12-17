using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of the origin that a sub-unit carries.</summary>
/// <remarks>
/// <para>Purpose: The reference keeps the origin on each sub-unit snapshot, so a sub-unit still has it after the strategic row of its parent is deleted. The port copies it at the start and stores it.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SubUnitOriginTests
{
    /// <summary>Reads the sub-unit's own origin before the parent's.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit whose parent is not in the roster still has its birth terrain and hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The origin of the sub-unit, and none for a sub-unit with neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASubUnitKeepsItsOriginWithoutItsParent()
    {
        var world = BattleWorld.Start();
        var origin = new UnitOrigin(world.Center, null, TerrainKind.Forest, false);
        SubUnit orphan = BattleWorld.Sub(world.Human, UnitType.Infantry, 90, world.Center);
        BattleContext context = FireFixtures.Over(world.With(orphan with { Origin = origin }), FireFixtures.Terrain([]));

        Assert.Equal(origin, context.OriginOf(context.Battle.SubUnits[0]));
        Assert.Equal(TerrainKind.Forest, context.FactsOf(context.Battle.SubUnits[0]).Birth);
        Assert.Null(context.OriginOf(orphan));
    }

    /// <summary>Stores the origin of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: A saved battle resumes with the same bonuses.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The origin survives a write and a read, and a battle without one reads without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOriginSurvivesTheMatchFile()
    {
        var world = BattleWorld.Start();
        var origin = new UnitOrigin(world.Center, world.Center, TerrainKind.Mountain, true) { Country = new BirthCountry("France", "FR") };
        SubUnit withOrigin = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Center) with { Origin = origin };
        SubUnit without = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, world.Center);

        Battle read = BattleJson.Read(BattleJson.Write(world.With(withOrigin, without).Battle));

        Assert.Equal(origin, read.SubUnits[0].Origin);
        Assert.Null(read.SubUnits[1].Origin);
    }
}
