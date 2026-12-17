using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Tests the movement points of a sub-unit in a battle beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the movement cases of the reference's <c>tacticalTerrainCombatModifiers.test.ts</c> and compares the budget of every exported march case with the port's.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchBudgetsTests
{
    /// <summary>Makes a sub-unit of seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cases use a bare record with an id, a type and a cell.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A sub-unit that is not embarked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The cell.</param>
    private static SubUnit Sub(UnitType type, HexCell cell) => new(new SubUnitId(UnitId.TryParse("h1-i1") ?? throw new InvalidDataException("Bad unit"), 1), BattleFixtures.Bare().Parties.Lead, type, cell);

    /// <summary>Gives the budget of a sub-unit in a battle of only that sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The effective budget.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="terrain">The terrain.</param>
    private static int Budget(SubUnit unit, TacticalTerrain terrain) =>
        MarchBudgets.Effective(BattleFixtures.Bare(unit), terrain, unit, [unit], unit.Type, []);

    /// <summary>Armor on plains keeps the baseline budget.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first movement case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorOnPlainsKeepsTheBaselineBudget()
    {
        HexCell plains = BattleHexFixtures.Cell(41, 51);
        var terrain = new TacticalTerrain(new Dictionary<HexCell, TerrainKind> { [plains] = TerrainKind.Plains }, TerrainKind.Plains, TerrainFlags.None, new Dictionary<HexCell, TransportMasks>());

        Assert.Equal(BattleRanges.Movement(UnitType.Armor), Budget(Sub(UnitType.Armor, plains), terrain));
    }

    /// <summary>Armor in forest has the infantry budget and infantry in a town has 1.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second movement case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2 and 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorInForestHasTheInfantryBudgetAndInfantryInATownHasOne()
    {
        HexCell forest = BattleHexFixtures.Cell(42, 52);
        HexCell urban = BattleHexFixtures.Cell(42, 53);
        var forested = new TacticalTerrain(new Dictionary<HexCell, TerrainKind> { [forest] = TerrainKind.Forest }, TerrainKind.Plains, TerrainFlags.None, new Dictionary<HexCell, TransportMasks>());
        var town = new TacticalTerrain(new Dictionary<HexCell, TerrainKind> { [urban] = TerrainKind.Plains }, TerrainKind.Plains, TerrainFlags.None with { Urban = new HashSet<HexCell> { urban } }, new Dictionary<HexCell, TransportMasks>());

        Assert.Equal(2, Budget(Sub(UnitType.Armor, forest), forested));
        Assert.Equal(1, Budget(Sub(UnitType.Infantry, urban), town));
    }

    /// <summary>The budget is never zero for a unit that marches, and air and missiles stay at zero.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third movement case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0 for air and missile, at least 1 for infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBudgetIsNeverZeroForAUnitThatMarches()
    {
        HexCell cell = BattleHexFixtures.Cell(48, 58);
        var terrain = new TacticalTerrain(new Dictionary<HexCell, TerrainKind> { [cell] = TerrainKind.Plains }, TerrainKind.Plains, TerrainFlags.None, new Dictionary<HexCell, TransportMasks>());

        Assert.Equal(0, Budget(Sub(UnitType.Air, cell), terrain));
        Assert.Equal(0, Budget(Sub(UnitType.Missile, cell), terrain));
        Assert.True(Budget(Sub(UnitType.Infantry, cell), terrain) >= 1);
    }

    /// <summary>The budget of every exported march case equals the port's.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the budget of each case, which depends on the battle's terrain, weather and the unit's tags.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal budgets in all cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBudgetOfEveryExportedMarchCaseEqualsThePorts()
    {
        Dictionary<string, GoldenCase> starts = ExportedBattles.Starts()
            .Where(entry => entry.Answer.GetProperty("snapshot").ValueKind == JsonValueKind.Object)
            .ToDictionary(entry => entry.Text(3), StringComparer.Ordinal);
        int compared = 0;
        foreach (GoldenCase move in ExportedBattles.Moves())
        {
            JsonElement flags = move.Args[4];
            GoldenCase start = starts[flags.GetProperty("battle").GetString() ?? string.Empty];
            (GameMap map, MatchState opening) = CombatStates.Start(start.Args[0], (uint)start.Number(1));
            Battle battle = ExportedBattleSnapshots.Read(start.Answer.GetProperty("snapshot"), opening);
            SubUnitId id = SubUnitId.TryParse(flags.GetProperty("subUnit").GetString()) ?? throw new InvalidDataException("Bad sub-unit");
            SubUnit unit = battle.SubUnits.First(sub => sub.Id == id);
            MatchState before = CombatStates.With(map, opening, start.Answer.GetProperty("before"));
            ImmutableArray<WeatherState> tags = WeatherRules.TagsFor(map, before.Units.First(parent => parent.Id == id.Parent).Origin.StrategicCell);
            UnitType moveType = Enum.Parse<UnitType>(move.Text(1), true);

            int budget = MarchBudgets.Effective(battle, TacticalTerrain.Of(map, battle), unit, battle.SubUnits, moveType, tags);

            Assert.Equal(move.Answer.GetProperty("budget").GetInt32(), budget);
            compared++;
        }

        Assert.Equal(ExportedBattles.Moves().Count, compared);
    }
}
