using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the sync of embarked cargo to its carrier.</summary>
/// <remarks>
/// <para>Purpose: Ports the three cases of the reference's <c>tacticalEmbarkedCargoSync.test.ts</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EmbarkedCargoSyncTests
{
    /// <summary>Moves cargo onto its carrier's cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's ship and air cases, with the input left as it was.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cargo stands on the carrier's cell and the input list is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(UnitType.Naval)]
    [InlineData(UnitType.Air)]
    public void CargoMovesOntoItsCarrierWithoutChangingTheInput(UnitType carrierType)
    {
        var world = BattleWorld.Start();
        SubUnit carrier = BattleWorld.Sub(world.Ai, carrierType, 1, world.Core[0]);
        SubUnit cargo = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Core[1], carrier.Id);
        ImmutableArray<SubUnit> input = [carrier, cargo];

        ImmutableArray<SubUnit> output = EmbarkedCargo.Sync(input);

        Assert.Equal(world.Core[0], output[1].Cell);
        Assert.Equal(world.Core[1], cargo.Cell);
        Assert.Equal(world.Core[1], input[1].Cell);
    }

    /// <summary>Keeps a row whose carrier is missing or is a land unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The rows come back as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWhoseCarrierIsMissingOrIsNotAShipOrAnAirUnitIsKept()
    {
        var world = BattleWorld.Start();
        SubUnit missing = BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Core[1], BattleWorld.Id(UnitType.Naval, 9));
        SubUnit onLand = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, world.Core[2], BattleWorld.Id(UnitType.Infantry, 3));
        SubUnit other = BattleWorld.Sub(world.Ai, UnitType.Infantry, 3, world.Core[3]);

        ImmutableArray<SubUnit> output = EmbarkedCargo.Sync([missing, onLand, other]);

        Assert.Same(missing, output[0]);
        Assert.Same(onLand, output[1]);
        Assert.Same(other, output[2]);
    }
}
