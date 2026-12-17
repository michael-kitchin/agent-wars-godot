using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Which ground blocks which unit type from entering.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MovementEffectsTests
{
    /// <summary>Gives the facts of a plains cell, with changes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>cell(overrides)</c>.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A plains cell without flags, or the cell with the given kind and flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    /// <param name="road">Whether a side carries a road.</param>
    /// <param name="rubble">Whether the cell is rubble.</param>
    /// <param name="seaport">Whether the cell is a seaport.</param>
    private static MovementEffects.CellInput Cell(TerrainKind kind, bool road = false, bool rubble = false, bool seaport = false) =>
        new(kind, false, rubble, seaport, road, false);

    /// <summary>Armor cannot enter mountain, wetlands or arctic, and a road or a terrain bonus stop is not a block.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCannotEnterMountainWetlandsOrArcticAndARoadOrBonusStopIsNotABlock()
    {
        Assert.True(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Mountain), false));
        Assert.True(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Wetlands), false));
        Assert.True(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Arctic), false));
        Assert.False(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Mountain, road: true), false));
        Assert.True(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Mountain, road: true, rubble: true), false));
        Assert.False(MovementEffects.Blocks(UnitType.Armor, Cell(TerrainKind.Mountain), true));
    }

    /// <summary>Naval cannot enter plains, and a seaport is navigable.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalCannotEnterPlainsAndASeaportIsNavigable()
    {
        Assert.True(MovementEffects.Blocks(UnitType.Naval, Cell(TerrainKind.Plains), false));
        Assert.False(MovementEffects.Blocks(UnitType.Naval, Cell(TerrainKind.Plains, seaport: true), false));
    }

    /// <summary>Infantry can enter forest, and water stays hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCanEnterForestAndWaterStaysHidden()
    {
        Assert.False(MovementEffects.Blocks(UnitType.Infantry, Cell(TerrainKind.Forest), false));
        Assert.False(MovementEffects.Blocks(UnitType.Infantry, Cell(TerrainKind.Water), false));
    }
}
