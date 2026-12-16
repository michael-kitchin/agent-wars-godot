using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>The three cells of a straight line in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tool fixture, a near, a middle and a far cell, each next to the one before.</para>
/// <para>When to use: By the tests of the battle tools.</para>
/// <para>Expected outcome: The three cells lie in the battle's footprint.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Near">The first cell</param>
/// <param name="Mid">The cell between</param>
/// <param name="Far">The last cell</param>
internal sealed record ToolLine(HexCell Near, HexCell Mid, HexCell Far)
{
    /// <summary>Finds a line in a battle's footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The line starts at the middle of the core, so it is inside the footprint on any map.</para>
    /// <para>When to use: Once for each fixture.</para>
    /// <para>Expected outcome: Three cells whose distances are 1 and 2.</para>
    /// <para>Exceptions: Throws when the footprint holds no such line.</para>
    /// </remarks>
    /// <param name="world">The battle world</param>
    public static ToolLine In(BattleWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        HexCell near = world.Center;
        foreach (HexCell far in HexGrid.Disk(near, 2).Where(cell => HexRange.Distance(near, cell) == 2))
        {
            foreach (HexCell mid in RoadRailLinks.Neighbors(near))
            {
                if (HexRange.Distance(mid, far) == 1 && world.Cells.Contains(mid) && world.Cells.Contains(far))
                {
                    return new ToolLine(near, mid, far);
                }
            }
        }

        throw new InvalidOperationException("The footprint holds no line of three cells.");
    }
}

/// <summary>Builds battle views for the tests of the battle tools.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTacticalToolFixture</c>: units on the near, middle or far cell of a line, with chosen terrain.</para>
/// <para>When to use: By the tests of the battle tools.</para>
/// <para>Expected outcome: A view on plains unless a cell is given another terrain.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleToolFixtures
{
    /// <summary>Makes a view of the AI's battle.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the units on the world's battle and gives the cells their terrain.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A view of the AI seat, whose cells are plains but for those named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world</param>
    /// <param name="units">The sub-units</param>
    /// <param name="terrain">The terrain of single cells</param>
    /// <param name="change">A change to the battle, or null</param>
    public static BattleView ViewOf(BattleWorld world, IEnumerable<SubUnit> units, IReadOnlyDictionary<HexCell, TerrainKind>? terrain = null, Func<Battle, Battle>? change = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        BattleContext context = world.With([.. units]);
        context = context with
        {
            Terrain = PlannerFixtures.Ground(TerrainKind.Plains, context.Area.Cells.Select(cell => (cell, terrain is not null && terrain.TryGetValue(cell, out TerrainKind kind) ? kind : TerrainKind.Plains))),
            Battle = change is null ? context.Battle : change(context.Battle),
        };
        return new BattleView(context, world.Ai.Seat ?? throw new InvalidOperationException("The AI has no seat."));
    }

    /// <summary>Makes a birth record that sets only the terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain bonus reads the birth terrain kind alone.</para>
    /// <para>When to use: For units in terrain bonus tests.</para>
    /// <para>Expected outcome: An origin in the world's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The battle world</param>
    /// <param name="kind">The birth terrain kind</param>
    public static UnitOrigin Birth(BattleWorld world, TerrainKind kind)
    {
        ArgumentNullException.ThrowIfNull(world);
        return new UnitOrigin(world.Hex, null, kind, false);
    }
}
