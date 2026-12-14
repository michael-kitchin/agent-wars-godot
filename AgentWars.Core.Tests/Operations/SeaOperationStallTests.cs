using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the sail watch, ported from the reference's stall tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the first sighting, the stall turns, the restart and the key.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaOperationStallTests
{
    /// <summary>Makes a transit operation with a stored sail watch.</summary>
    /// <remarks>
    /// <para>Purpose: The stall cases vary only the watch.</para>
    /// <para>When to use: Called by the cases.</para>
    /// <para>Expected outcome: A sea transit of <c>inf-a</c> on <c>ship-1</c> holding the watch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="watch">The stored watch, or null for none.</param>
    private static Operation Transit(SailWatch? watch = null) => StepScene.Operation(OperationPhase.Transit, ["inf-a"], ["ship-1"]) with { SailWatch = watch };

    /// <summary>The first sighting starts the watch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A watch since the turn, not stalled.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFirstSightingStartsTheWatch()
    {
        StepScene scene = new StepScene().Place(Port, "ship-1");
        scene.Turn = 5;

        (SailWatch watch, bool stalled) = SeaOperationStall.Watch(Transit(), scene.Facts(), [Unit("ship-1")]);

        Assert.Equal(new SailWatch(Unit("ship-1") + "@" + Hex(Port), 5), watch);
        Assert.False(stalled);
    }

    /// <summary>Ships on the same hexes stall after the stall turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Not stalled two turns later and stalled three turns later.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ShipsOnTheSameHexesStallAfterTheStallTurns()
    {
        SailWatch stored = new(Unit("ship-1") + "@" + Hex(Port), 5);
        StepScene early = new StepScene().Place(Port, "ship-1");
        early.Turn = 7;
        StepScene late = new StepScene().Place(Port, "ship-1");
        late.Turn = 8;

        (SailWatch watch, bool earlyStalled) = SeaOperationStall.Watch(Transit(stored), early.Facts(), [Unit("ship-1")]);

        Assert.False(earlyStalled);
        Assert.Equal(stored, watch);
        Assert.True(SeaOperationStall.Watch(Transit(stored), late.Facts(), [Unit("ship-1")]).Stalled);
    }

    /// <summary>A ship that moved restarts the watch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A new watch with the new hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AShipThatMovedRestartsTheWatch()
    {
        StepScene scene = new StepScene().Place("sea-2", "ship-1");
        scene.Turn = 9;

        (SailWatch watch, bool stalled) = SeaOperationStall.Watch(Transit(new SailWatch(Unit("ship-1") + "@" + Hex(Port), 5)), scene.Facts(), [Unit("ship-1")]);

        Assert.Equal(new SailWatch(Unit("ship-1") + "@" + Hex("sea-2"), 9), watch);
        Assert.False(stalled);
    }

    /// <summary>The key sorts ships and names a missing hex as empty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sorted key.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheKeySortsShipsAndNamesAMissingHexAsEmpty()
    {
        StepScene scene = new StepScene().Place("x", "ship-1");

        Assert.Equal(Unit("ship-1") + "@" + Hex("x") + "," + Unit("ship-2") + "@", SeaOperationStall.ShipHexKey([Unit("ship-2"), Unit("ship-1")], scene.Facts()));
    }
}
