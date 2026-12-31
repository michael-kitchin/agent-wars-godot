using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>What the combat ledger notes for the service record.</summary>
public sealed class ServiceNotesTests
{
    /// <summary>Defenders are under fire. An attacker is under fire only when return fire could reach it.</summary>
    [Fact]
    public void RangedFireNotesWhoWasUnderFire()
    {
        var scene = new CombatScene(2);
        HexCell target = scene.Land(20);
        HexCell near = HexGrid.Disk(target, 1).First(cell => cell != target);
        HexCell far = HexGrid.Disk(target, 2).First(cell => !HexGrid.Disk(target, 1).Contains(cell));
        MatchUnit attacker = scene.Place(1, UnitType.Naval, far);
        MatchUnit defender = scene.Place(2, UnitType.Armor, target);
        CombatLedger ledger = scene.Ledger(0.99, 0.99, 0.99, 0.99).Ledger;

        RangedFire.Resolve(ledger, [new RangedAttack(attacker.Id, target)]);

        Assert.True(ledger.Fought[defender.Id]);
        Assert.False(ledger.Fought[attacker.Id]);

        MatchUnit close = scene.Place(1, UnitType.Armor, near);
        ledger = scene.Ledger(0.99, 0.99, 0.99, 0.99).Ledger;
        RangedFire.Resolve(ledger, [new RangedAttack(close.Id, target)]);
        Assert.True(ledger.Fought[close.Id]);
    }

    /// <summary>Every unit of a melee is under fire.</summary>
    [Fact]
    public void MeleeNotesEveryUnitUnderFire()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit one = scene.Place(1, UnitType.Infantry, cell);
        MatchUnit two = scene.Place(2, UnitType.Infantry, cell);
        CombatLedger ledger = scene.Ledger(0.99, 0.99, 0.99, 0.99).Ledger;

        Melee.Resolve(ledger, new HashSet<HexCell>());

        Assert.True(ledger.Fought[one.Id] && ledger.Fought[two.Id]);
    }

    /// <summary>Only a unit with a weapon can put an aircraft under fire.</summary>
    [Fact]
    public void OnlyAnArmedDefenderIsAShooter()
    {
        var scene = new CombatScene(2);
        HexCell cell = scene.Land(20);
        MatchUnit missile = scene.Place(2, UnitType.Missile, cell);
        MatchUnit armor = scene.Place(2, UnitType.Armor, cell);

        Assert.False(AntiAirFire.HasShooter([missile]));
        Assert.True(AntiAirFire.HasShooter([missile, armor]));
    }
}
