using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks the loss of air units that are left without a base.</summary>
/// <remarks>
/// <para>Purpose: Covers the two cases of the reference's test of the rule.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: An air unit in a hex shared with another owner's units survives, and a sole stranded one goes with its cargo.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InvalidAirBaseTests
{
    /// <summary>An air unit on a hex where units of another owner stand survives.</summary>
    /// <remarks>
    /// <para>Purpose: A hex with units of two owners is contested, and the rule leaves its air units alone.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both units remain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitSharingAHexWithAnOpponentSurvives()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(3);
        MatchUnit air = scene.Place(1, UnitType.Air, cell);
        scene.Place(2, UnitType.Infantry, cell);
        (CombatLedger ledger, _) = scene.Ledger();
        InvalidAirBase.Remove(ledger);
        Assert.Contains(ledger.State.Units, unit => unit.Id == air.Id);
        Assert.Empty(ledger.Losses);
    }

    /// <summary>A sole air unit with no airport under its owner's control is removed with its aboard infantry only.</summary>
    /// <remarks>
    /// <para>Purpose: The cargo goes with the carrier, and free infantry in the hex stays.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air unit and its passenger are lost, the free infantry is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASoleStrandedAirUnitIsRemovedWithItsCargoOnly()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(3);
        MatchUnit air = scene.Place(1, UnitType.Air, cell);
        MatchUnit aboard = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit free = scene.Place(1, UnitType.Infantry, cell);
        scene.SetCarrier(aboard.Id, air.Id);
        (CombatLedger ledger, _) = scene.Ledger();
        InvalidAirBase.Remove(ledger);
        Assert.DoesNotContain(ledger.State.Units, unit => unit.Id == air.Id || unit.Id == aboard.Id);
        Assert.Contains(ledger.State.Units, unit => unit.Id == free.Id);
        Assert.Contains(ledger.Losses, loss => loss.Unit == air.Id && loss.Cause == LossCause.AirBaseLost);
        Assert.DoesNotContain(ledger.Losses, loss => loss.Unit == free.Id);
    }
}
