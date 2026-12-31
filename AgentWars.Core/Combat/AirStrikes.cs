using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the air strikes of a turn.</summary>
/// <remarks>
/// <para>Purpose: An air unit rolls one die against its target. A strike on units kills the first of the enemies in casualty order and draws anti-air fire. A strike on infrastructure rubbles cells and always draws counter-fire.</para>
/// <para>When to use: After missiles, before air drops.</para>
/// <para>Expected outcome: Lost units, rubble, pruned queues, dice and infrastructure losses on the ledger.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AirStrikes
{
    /// <summary>Resolves the strikes.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the strikes by the unit's base hex, then by unit ID in text order. A strike that fails its check again is skipped without a draw. When the phase is over, the cargo of the carriers it lost is removed.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The ledger holds the new state and the records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="strikes">The strikes of all owners in the order they were given.</param>
    public static void Resolve(CombatLedger ledger, IEnumerable<AirStrike> strikes)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(strikes);
        GameLog.Debug("Resolving the air strikes of turn {0}", ledger.State.TurnNumber);
        List<AirStrike> sorted =
        [
            .. strikes.Select(strike => (Strike: strike, Unit: ledger.State.Units.FirstOrDefault(unit => unit.Id == strike.Unit)))
                .Where(row => row.Unit is not null)
                .OrderBy(row => row.Unit!.Cell)
                .ThenBy(row => row.Strike.Unit.ToString(), StringComparer.Ordinal)
                .Select(row => row.Strike),
        ];
        foreach (AirStrike strike in sorted)
        {
            if (AirRules.CheckForOwner(ledger.Map, ledger.State, strike) is null)
            {
                Strike(ledger, strike);
            }
        }

        CombatLosses.RemoveStrandedCargo(ledger);
    }

    /// <summary>Carries out one strike.</summary>
    /// <remarks>
    /// <para>Purpose: Rolls the striker's die and passes the result to the branch for the target.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The ledger is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="strike">The strike.</param>
    private static void Strike(CombatLedger ledger, AirStrike strike)
    {
        MatchUnit striker = ledger.State.Units.First(unit => unit.Id == strike.Unit);
        int cover = strike.TargetType == StrikeTarget.Units ? HitNumbers.Cover(ledger.Map, strike.Target, TerrainCoverShooter.Air) : 0;
        int threshold = RollNumbers.AirStrike(ledger, striker, strike.Target, cover);
        int attackDie = ledger.AirDice.Count;
        ImmutableArray<UnitId> aboard = [.. Cargo.Passengers(ledger.State, striker.Id).Select(unit => unit.Id)];
        bool hit = DieRolling.Roll(ledger, ledger.AirDice, new RollSource(DieRollKind.AirStrike, striker.Owner, UnitType.Air, strike.Target), threshold);
        if (strike.TargetType == StrikeTarget.Units)
        {
            AgainstUnits(ledger, striker, strike.Target, hit);
        }
        else
        {
            AgainstInfrastructure(ledger, striker, strike.Target, strike.TargetType, hit);
        }

        ledger.Flights.Add(new FlightRecord { Unit = striker.Id, Owner = striker.Owner, From = striker.Cell, To = strike.Target, Returns = ledger.State.Units.Any(unit => unit.Id == striker.Id), Landed = [], AttackDie = attackDie, Aboard = aboard });
    }

    /// <summary>Resolves a strike on the units of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hit takes the first enemy in casualty order that does not ride in a living air unit, unless a fortification absorbs it. Then, hit or not, the defenders fire at the striker.</para>
    /// <para>When to use: By <see cref="Strike"/>.</para>
    /// <para>Expected outcome: The ledger is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="striker">The air unit.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="hit">Whether the strike hit.</param>
    private static void AgainstUnits(CombatLedger ledger, MatchUnit striker, HexCell target, bool hit)
    {
        MatchState state = ledger.State;
        List<MatchUnit> enemies = [.. state.Units.Where(unit => unit.Cell == target && unit.Owner != striker.Owner)];
        List<MatchUnit> defenders = Defenders(ledger, target, striker.Owner);
        List<MatchUnit> victims = [.. enemies.Where(unit => !Cargo.RidesInAir(state, unit))];
        ledger.NoteFight(striker.Id, AntiAirFire.HasShooter(defenders));
        foreach (MatchUnit enemy in victims)
        {
            ledger.NoteFight(enemy.Id, true);
        }

        if (hit && victims.Count > 0)
        {
            MatchUnit victim = CombatHits.NextVictim(ledger, victims)!;
            if (!FortificationCombat.AbsorbHit(ledger, target, victim.Owner) && CombatHits.Apply(ledger, victim, new HitSource(target, LossCause.AirStrike, striker.Owner)))
            {
                ledger.StrikeKills[victim.Id] = striker.Id;
            }
        }

        if (AntiAirFire.Roll(ledger, target, defenders, striker) is { } shooter)
        {
            CombatLosses.RemoveKeepingCargo(ledger, striker, target, LossCause.AntiAir, shooter.Owner);
        }
    }

    /// <summary>Resolves a strike on a city, airport or seaport.</summary>
    /// <remarks>
    /// <para>Purpose: A hit picks cells to rubble. A destroyed airport takes every air unit in the hex. Counter-fire is always rolled, even when the striker is gone already.</para>
    /// <para>When to use: By <see cref="Strike"/>.</para>
    /// <para>Expected outcome: The ledger is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="striker">The air unit.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="type">The kind of infrastructure.</param>
    /// <param name="hit">Whether the strike hit.</param>
    private static void AgainstInfrastructure(CombatLedger ledger, MatchUnit striker, HexCell target, StrikeTarget type, bool hit)
    {
        ledger.NoteFight(striker.Id, AntiAirFire.HasShooter(Defenders(ledger, target, striker.Owner)));
        if (hit)
        {
            (int rubbled, int stripped) = Destroy(ledger, target, type);
            int airUnits = 0;
            if (rubbled > 0)
            {
                if (type == StrikeTarget.Airport)
                {
                    ImmutableArray<MatchUnit> based = [.. ledger.State.Units.Where(unit => unit.Cell == target && unit.Type == UnitType.Air)];
                    CombatLosses.Remove(ledger, based, target, LossCause.AirBaseLost, striker.Owner);
                    foreach (MatchUnit enemy in based.Where(unit => unit.Owner != striker.Owner))
                    {
                        ledger.StrikeKills[enemy.Id] = striker.Id;
                    }

                    airUnits = based.Length;
                }

                if (type == StrikeTarget.Urban)
                {
                    ledger.StrikeCityCells.Add((striker.Id, target, rubbled));
                }

                ledger.State = QueuePruning.Apply(ledger.Map, ledger.State, target);
            }

            if (stripped > 0)
            {
                ledger.FortificationsLost[target] = ledger.FortificationsLost.GetValueOrDefault(target) + stripped;
            }

            if (rubbled > 0 || airUnits > 0)
            {
                ledger.InfrastructureLosses.Add(new InfrastructureLoss(target, type, rubbled, airUnits, striker.Owner));
            }
        }

        var source = new RollSource(DieRollKind.CounterFire, null, null, target, type);
        if (DieRolling.Roll(ledger, ledger.AirDice, source, CombatValues.CounterFireThreshold(type)) && ledger.State.Units.Any(unit => unit.Id == striker.Id))
        {
            CombatHits.Apply(ledger, striker, new HitSource(target, LossCause.AntiAir, null));
        }
    }

    /// <summary>Picks the cells that a strike on infrastructure hits.</summary>
    /// <remarks>
    /// <para>Purpose: For a city, up to the map's number of urban cells per hit, and once for an airport or seaport. Each pick is drawn from the cells that have the feature and are not rubble, and taken out of the pool. A fortified pick loses its fortification and counts as a pick. An empty pool draws nothing.</para>
    /// <para>When to use: By <see cref="AgainstInfrastructure"/>.</para>
    /// <para>Expected outcome: The cells rubbled and the fortifications stripped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="type">The kind of infrastructure.</param>
    private static (int Rubbled, int Stripped) Destroy(CombatLedger ledger, HexCell hex, StrikeTarget type)
    {
        HexInfrastructure current = CellFeatures.Count(ledger.Map, ledger.State, hex);
        int count = type switch
        {
            StrikeTarget.Urban => Math.Min(ledger.Map.Profile.Rules.StrategicStrikeUrbanCells, current.UrbanCells),
            StrikeTarget.Airport => Math.Min(1, current.Airports),
            _ => Math.Min(1, current.Seaports),
        };
        List<HexCell> pool =
        [
            .. CellFeatures.Of(ledger.Map, hex).Order().Where(cell =>
            {
                TacticalFeatures features = CellFeatures.Now(ledger.Map, ledger.State, cell);
                return !ledger.State.Rubble.ContainsKey(cell) && (type == StrikeTarget.Urban ? features.IsUrban : type == StrikeTarget.Airport ? features.IsAirport : features.IsSeaport);
            }),
        ];
        int rubbled = 0;
        int stripped = 0;
        for (int picks = 0; pool.Count > 0 && picks < count; picks++)
        {
            int index = (int)Math.Floor(ledger.Dice.Next() * pool.Count);
            HexCell cell = pool[index];
            pool.RemoveAt(index);
            if (ledger.State.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified) && fortified.Contains(cell))
            {
                ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(hex, fortified.Remove(cell)) };
                stripped++;
                continue;
            }

            TacticalFeatures lost = new(type == StrikeTarget.Urban, type == StrikeTarget.Airport, type == StrikeTarget.Seaport);
            ledger.State = InfrastructureDamage.Destroy(ledger.Map, ledger.State, cell, lost);
            rubbled++;
        }

        return (rubbled, stripped);
    }

    /// <summary>Tells whether a unit type is a land unit.</summary>
    /// <remarks>
    /// <para>Purpose: Only land units can sit out a fight as cargo.</para>
    /// <para>When to use: When the defenders of a strike are listed.</para>
    /// <para>Expected outcome: True for infantry and armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    /// <summary>Lists the units in a hex that can answer an aircraft: another owner's, without the land units that sit out.</summary>
    /// <param name="ledger">The ledger.</param>
    /// <param name="target">The hex.</param>
    /// <param name="owner">The aircraft's owner.</param>
    private static List<MatchUnit> Defenders(CombatLedger ledger, HexCell target, Owner owner) =>
        [.. ledger.State.Units.Where(unit => unit.Cell == target && unit.Owner != owner && (!IsLand(unit.Type) || !Cargo.SitsOut(ledger.Map, ledger.State, unit)))];

    private static bool IsLand(UnitType type) => type is UnitType.Infantry or UnitType.Armor;
}
