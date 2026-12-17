using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The air strike checks of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrikeChecksTests
{
    /// <summary>A margin cell is a legal unit air-strike target and not an infrastructure target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarginCellIsALegalUnitStrikeTargetAndNotAnInfrastructureTarget()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell airCell = world.Core[0];
        HexCell margin = world.Cells.First(cell => !world.Core.Contains(cell));
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, airCell);
        SubUnit enemy = BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, margin);
        BattleContext context = world.With(air, enemy);

        Assert.True(StrikeChecks.ValidateGroup(context, [air.Id], margin, StrikeTarget.Units, world.Human).IsValid);
        foreach (StrikeTarget type in new[] { StrikeTarget.Urban, StrikeTarget.Airport, StrikeTarget.Seaport })
        {
            Assert.False(StrikeChecks.ValidateGroup(context, [air.Id], margin, type, world.Human).IsValid);
        }

        Assert.False(StrikeChecks.ValidateForAi(context, new BeatStrike(air.Id, margin, StrikeTarget.Urban)).IsValid);
    }

    /// <summary>An AI strike refuses a human side's unit and accepts an AI air unit that is based at an airport and has an enemy at the target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiStrikeRefusesAHumanUnitAndAcceptsItsOwnAirUnit()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell airCell = world.Core[0];
        HexCell target = world.Core[1];
        SubUnit human = BattleWorld.Sub(world.Human, UnitType.Air, 1, airCell);
        SubUnit ai = BattleWorld.Sub(world.Ai, UnitType.Air, 2, airCell);
        SubUnit enemy = BattleWorld.Sub(world.Human, UnitType.Infantry, 3, target);
        BattleContext context = world.With(human, ai, enemy);

        Assert.Equal("Only opponent units can execute tactical AI strikes", StrikeChecks.ValidateForAi(context, new BeatStrike(human.Id, target, StrikeTarget.Units)).Reason);
        Assert.True(StrikeChecks.ValidateForAi(context, new BeatStrike(ai.Id, target, StrikeTarget.Units)).IsValid);
        Assert.Equal(OrderMessages.NoEnemyUnits, StrikeChecks.ValidateForAi(context, new BeatStrike(ai.Id, world.Core[2], StrikeTarget.Units)).Reason);
    }
}
