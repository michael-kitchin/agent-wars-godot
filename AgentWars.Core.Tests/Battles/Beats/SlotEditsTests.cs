using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the slot edits of a battle and of the roster sync that follows.</summary>
/// <remarks>
/// <para>Purpose: Covers the checks of the reference's <c>projectTacticalSealiftSlotChange</c> and its session wrapper.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SlotEditsTests
{
    /// <summary>The parent of the ship that the scene adds.</summary>
    /// <remarks>
    /// <para>Purpose: Names a strategic unit that the edits board and unload.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly UnitId ShipParent = BattleWorld.Id(UnitType.Naval, 90).Parent;

    /// <summary>The parent of the first infantry that the scene adds.</summary>
    /// <remarks>
    /// <para>Purpose: Names a strategic unit that the edits board and unload.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly UnitId FirstInfantry = BattleWorld.Id(UnitType.Infantry, 91).Parent;

    /// <summary>The parent of the second infantry that the scene adds.</summary>
    /// <remarks>
    /// <para>Purpose: Names a strategic unit that the edits board and unload.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly UnitId SecondInfantry = BattleWorld.Id(UnitType.Infantry, 92).Parent;

    /// <summary>The parent of the tank that the scene adds.</summary>
    /// <remarks>
    /// <para>Purpose: Names a strategic unit that the edits board and unload.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly UnitId TankParent = BattleWorld.Id(UnitType.Armor, 93).Parent;

    /// <summary>The parent of the air unit that the scene adds.</summary>
    /// <remarks>
    /// <para>Purpose: Names a strategic unit that the edits board and unload.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly UnitId AirParent = BattleWorld.Id(UnitType.Air, 94).Parent;

    /// <summary>Builds a battle on a coastal hex with a ship, two infantry, a tank and an air unit of the human on one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the edits something to carry.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The battle context, the human and the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static (BattleContext Context, Owner Side, HexCell Cell) Scene()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell cell) = RangedRubbleTests.Find(world, (hex, _) => hex.Terrain == TerrainKind.Coastal);
        MatchUnit template = world.State.Units.First(unit => unit.Owner == world.Human);
        MatchUnit[] added = [.. new[] { ShipParent, FirstInfantry, SecondInfantry, TankParent, AirParent }.Select(id => template with { Id = id, Cell = cell })];
        MatchState state = world.State with { Units = [.. world.State.Units, .. added] };
        SubUnit[] subs = [.. added.Select(unit => new SubUnit(new SubUnitId(unit.Id, 1), world.Human, unit.Type, cell))];
        Battle battle = found.Battle with { SubUnits = [.. subs] };
        return (FireFixtures.Over(BattleContext.Of(world.Map, state, battle), FireFixtures.Terrain([])), world.Human, cell);
    }

    /// <summary>Keeps the state and battle of an accepted edit for the next one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case chain edits.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A context over the new state and battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BattleContext Next(BattleContext context, SlotEditResult result) =>
        FireFixtures.Over(BattleContext.Of(context.Map, result.State!, result.Battle!), FireFixtures.Terrain([]));

    /// <summary>Refuses a stack outside the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's footprint check.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The refusal names the footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellOutsideTheBattleIsRefused()
    {
        (BattleContext context, Owner side, _) = Scene();
        HexCell outside = context.Map.Hexes.Keys.First(cell => !context.Area.CellSet.Contains(cell));

        SlotEditResult result = SlotEdits.Apply(context, side, new SlotEdit(outside, new SubUnitId(ShipParent, 1), 1, null));

        Assert.Equal(SlotEdits.OutsideTheBattle, result.Refusal);
    }

    /// <summary>Refuses a carrier that is not in the stack.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's carrier check.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The refusal names the stack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACarrierThatIsNotInTheStackIsRefused()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();

        SlotEditResult result = SlotEdits.Apply(context, side, new SlotEdit(cell, new SubUnitId(FirstInfantry, 1), 1, null));

        Assert.Equal(SlotEdits.CarrierNotInStack, result.Refusal);
    }

    /// <summary>Boards infantry on a ship and writes the roster link.</summary>
    /// <remarks>
    /// <para>Purpose: The edit boards the unit and the parent follows.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The sub-unit is aboard and the parent carries the ship's parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FillingASlotBoardsTheUnitAndTheRoster()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();

        SlotEditResult result = SlotEdits.Apply(context, side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, new SubUnitId(FirstInfantry, 1)));

        Assert.Null(result.Refusal);
        Assert.Equal(new SubUnitId(ShipParent, 1), result.Battle!.SubUnits.First(unit => unit.Parent == FirstInfantry).EmbarkedOn);
        Assert.Equal(ShipParent, result.State!.Units.First(unit => unit.Id == FirstInfantry).Carrier);
    }

    /// <summary>Covers the slot after armor.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cover check.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A second edit on the covered slot is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorCoversTheNextSlot()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        SlotEditResult first = SlotEdits.Apply(context, side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, new SubUnitId(TankParent, 1)));

        SlotEditResult second = SlotEdits.Apply(Next(context, first), side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 2, new SubUnitId(FirstInfantry, 1)));

        Assert.Null(first.Refusal);
        Assert.Equal("That slot is filled by the armor in the slot before it.", second.Refusal);
    }

    /// <summary>The scene with the battle's hex named as another hex of the map, and the area and the stack kept in place.</summary>
    private static BattleContext OnHex(BattleContext context, HexCell hex) =>
        context with { Battle = context.Battle with { Hex = hex } };

    /// <summary>Turns a plain hex with no seaport into a wetland of the map, which the map of the scene may not have, and puts the battle on it.</summary>
    private static BattleContext OnWetland(BattleContext context)
    {
        HexCell hex = Bare(context, TerrainKind.Plains);
        GameMap map = context.Map with { Hexes = context.Map.Hexes.SetItem(hex, context.Map.Hexes[hex] with { Terrain = TerrainKind.Wetlands }) };
        return OnHex(context with { Map = map }, hex);
    }

    /// <summary>Finds a hex of the map with a terrain and no seaport.</summary>
    private static HexCell Bare(BattleContext context, TerrainKind kind) =>
        context.Map.Hexes.Values.First(hex => hex.Terrain == kind && !hex.Infrastructure.Seaports.Equals(1) && context.State.Infrastructure.GetValueOrDefault(hex.Cell).Seaports == 0).Cell;

    /// <summary>Lets a ship unload where the battle's hex allows it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference asked about the battle's own cell and refused every unload. The port asks about the battle's hex, as the boarding check does.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The ship loads and unloads on the coastal hex, and the unit stands free in the battle and in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipUnloadsWhereItsHexAllows()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        SlotEditResult first = SlotEdits.Apply(context, side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, new SubUnitId(FirstInfantry, 1)));

        SlotEditResult second = SlotEdits.Apply(Next(context, first), side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, null));

        Assert.Null(second.Refusal);
        Assert.Null(second.Battle!.SubUnits.First(unit => unit.Parent == FirstInfantry).EmbarkedOn);
        Assert.Null(second.State!.Units.First(unit => unit.Id == FirstInfantry).Carrier);
    }

    /// <summary>Refuses to unload a ship where the world map refuses it.</summary>
    /// <remarks>
    /// <para>Purpose: The hex of the battle decides, so a land hex with no seaport refuses the unload with the reference's text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The refusal says debark is not available, and the unit stays aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipCannotUnloadWhereTheWorldMapRefusesIt()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        SlotEditResult first = SlotEdits.Apply(context, side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, new SubUnitId(FirstInfantry, 1)));
        BattleContext inland = OnHex(Next(context, first), Bare(context, TerrainKind.Plains));

        SlotEditResult second = SlotEdits.Apply(inland, side, new SlotEdit(cell, new SubUnitId(ShipParent, 1), 1, null));

        Assert.Equal(SlotEdits.DebarkNotAvailable, second.Refusal);
    }

    /// <summary>Lets a ship in a wetland hex unload one unit and keep the other aboard, and refuses loading there.</summary>
    /// <remarks>
    /// <para>Purpose: A wetland allows unloading and not boarding. The slot edit puts the cargo back one unit at a time, so a unit that was already aboard must not be checked for boarding again.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unload is accepted, the other infantry stays aboard, and loading a unit is refused for want of a port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipInAWetlandUnloadsOneUnitAndKeepsTheOtherAboard()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        var ship = new SubUnitId(ShipParent, 1);
        SlotEditResult one = SlotEdits.Apply(context, side, new SlotEdit(cell, ship, 1, new SubUnitId(FirstInfantry, 1)));
        SlotEditResult two = SlotEdits.Apply(Next(context, one), side, new SlotEdit(cell, ship, 2, new SubUnitId(SecondInfantry, 1)));
        BattleContext wetland = OnWetland(Next(Next(context, one), two));

        SlotEditResult unloaded = SlotEdits.Apply(wetland, side, new SlotEdit(cell, ship, 1, null));
        SlotEditResult boarded = SlotEdits.Apply(wetland with { State = unloaded.State!, Battle = unloaded.Battle! }, side, new SlotEdit(cell, ship, 1, new SubUnitId(FirstInfantry, 1)));

        Assert.Null(unloaded.Refusal);
        Assert.Null(unloaded.Battle!.SubUnits.First(unit => unit.Parent == FirstInfantry).EmbarkedOn);
        Assert.Equal(ship, unloaded.Battle.SubUnits.First(unit => unit.Parent == SecondInfantry).EmbarkedOn);
        Assert.Equal(SlotEdits.NeedsPort, boarded.Refusal);
    }

    /// <summary>Lets an air unit take infantry and put it down again, and refuses armor.</summary>
    /// <remarks>
    /// <para>Purpose: Air carriers skip the port checks and carry only infantry.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Boarding and debarking succeed and armor is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirCarrierTakesOnlyInfantryAndMayUnloadAnywhere()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        var air = new SubUnitId(AirParent, 1);
        SlotEditResult armor = SlotEdits.Apply(context, side, new SlotEdit(cell, air, 1, new SubUnitId(TankParent, 1)));
        SlotEditResult boarded = SlotEdits.Apply(context, side, new SlotEdit(cell, air, 1, new SubUnitId(FirstInfantry, 1)));
        SlotEditResult unloaded = SlotEdits.Apply(Next(context, boarded), side, new SlotEdit(cell, air, 1, null));

        Assert.Equal("An air unit can carry only infantry.", armor.Refusal);
        Assert.Null(boarded.Refusal);
        Assert.Null(unloaded.Refusal);
        Assert.Null(unloaded.Battle!.SubUnits.First(unit => unit.Parent == FirstInfantry).EmbarkedOn);
        Assert.Null(unloaded.State!.Units.First(unit => unit.Id == FirstInfantry).Carrier);
    }

    /// <summary>Refuses a third infantry on an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The air unit has two slots.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The refusal is the air unit's full text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitHoldsTwoInfantryAtMost()
    {
        (BattleContext context, Owner side, HexCell cell) = Scene();
        var air = new SubUnitId(AirParent, 1);
        SlotEditResult one = SlotEdits.Apply(context, side, new SlotEdit(cell, air, 1, new SubUnitId(FirstInfantry, 1)));
        SlotEditResult two = SlotEdits.Apply(Next(context, one), side, new SlotEdit(cell, air, 2, new SubUnitId(SecondInfantry, 1)));

        SlotEditResult beyond = SlotEdits.Apply(Next(Next(context, one), two), side, new SlotEdit(cell, air, 3, null));

        Assert.Null(two.Refusal);
        Assert.Equal("That carrier has only 2 cargo slots.", beyond.Refusal);
    }
}
