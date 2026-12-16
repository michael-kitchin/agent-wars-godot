using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Where a missile starts in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests of the same name, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MissilePlacementTests
{
    /// <summary>A missile birth cell in the core is placed first and one outside is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two reference tests of the same meaning.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileBirthCellInTheCoreIsPlacedFirstAndOneOutsideIsIgnored()
    {
        BattleWorld world = BattleWorld.Start();
        HashSet<HexCell> core = [.. world.Core];
        HexCell birth = world.Core[3];
        HexCell outside = world.Cells.First(cell => !core.Contains(cell));

        Assert.Equal(birth, MissilePlacement.CellOrder(birth, core, world.Core)[0]);
        Assert.Equal(world.Core.Length, MissilePlacement.CellOrder(birth, core, world.Core).Count);
        Assert.Equal(world.Core, MissilePlacement.CellOrder(outside, core, world.Core));
        Assert.Equal(world.Core, MissilePlacement.CellOrder(null, core, world.Core));
    }
}
