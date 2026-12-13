using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the missile launches of a turn.</summary>
/// <remarks>
/// <para>Purpose: Each launch rolls one die for each feature of the target hex. A face at or below the printed attack of an air unit destroys it. A spent missile is no loss.</para>
/// <para>When to use: First in the turn's combat, before air strikes.</para>
/// <para>Expected outcome: Rubble, lost air units, pruned queues and one record for each launch.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MissileStrikes
{
    /// <summary>Resolves the launches.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the launches by the missile's hex, then by unit ID in text order. A launch that fails its check again is skipped without a draw.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The ledger holds the new state and one record for each launch that was carried out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="launches">The launches of all owners in the order they were given.</param>
    public static void Resolve(CombatLedger ledger, IEnumerable<MissileLaunch> launches)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(launches);
        GameLog.Debug("Resolving the missile launches of turn {0}", ledger.State.TurnNumber);
        List<(MissileLaunch Launch, HexCell From)> loaded =
        [
            .. launches.Select(launch => (Launch: launch, Unit: ledger.State.Units.FirstOrDefault(unit => unit.Id == launch.Unit)))
                .Where(row => row.Unit is not null)
                .Select(row => (row.Launch, From: row.Unit!.Cell))
                .OrderBy(row => row.From)
                .ThenBy(row => row.Launch.Unit.ToString(), StringComparer.Ordinal),
        ];
        foreach ((MissileLaunch launch, HexCell from) in loaded)
        {
            if (FireRules.CheckForOwner(ledger.Map, ledger.State, launch) is null)
            {
                Launch(ledger, launch, from);
            }
        }
    }

    /// <summary>Carries out one launch.</summary>
    /// <remarks>
    /// <para>Purpose: Rolls the target's features, removes lost air units, prunes the queue, spends the missile and records the result.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The ledger is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="launch">The launch.</param>
    /// <param name="from">The missile's hex.</param>
    private static void Launch(CombatLedger ledger, MissileLaunch launch, HexCell from)
    {
        MatchUnit missile = ledger.State.Units.First(unit => unit.Id == launch.Unit);
        HexCell target = launch.Target;
        Owner? controller = ledger.State.Control.TryGetValue(target, out Owner held) ? held : null;
        Counts counts = RollTarget(ledger, target);
        ImmutableArray<MatchUnit> airUnits = counts.AirportsDestroyed > 0
            ? [.. ledger.State.Units.Where(unit => unit.Cell == target && unit.Type == UnitType.Air)]
            : [];
        CombatLosses.Remove(ledger, airUnits, target, LossCause.Missile, missile.Owner);
        if (counts.UrbanDestroyed + counts.AirportsDestroyed + counts.SeaportsDestroyed > 0)
        {
            ledger.State = QueuePruning.Apply(ledger.Map, ledger.State, target);
        }

        ledger.State = ledger.State with
        {
            Units = [.. ledger.State.Units.Where(unit => unit.Id != missile.Id)],
            StandingOrders = ledger.State.StandingOrders.Remove(missile.Id),
        };
        ledger.Launches.Add(new MissileLaunchRecord
        {
            Unit = missile.Id,
            Owner = missile.Owner,
            From = from,
            Target = target,
            TargetController = controller,
            UrbanBefore = counts.UrbanBefore,
            UrbanDestroyed = counts.UrbanDestroyed,
            AirportsBefore = counts.AirportsBefore,
            AirportsDestroyed = counts.AirportsDestroyed,
            SeaportsBefore = counts.SeaportsBefore,
            SeaportsDestroyed = counts.SeaportsDestroyed,
            FortificationsBefore = counts.FortificationsBefore,
            FortificationsDestroyed = counts.FortificationsDestroyed,
            DestroyedAirUnits = [.. airUnits.Select(unit => unit.Id)],
        });
        AddInfrastructureLosses(ledger, missile.Owner, target, counts, airUnits.Length);
    }

    /// <summary>Rolls one die for each feature of the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: A fortified cell rolls once and loses only its fortification. Any other cell rolls for its city, airport and seaport, in that order, for each feature it still has. A roll at or below the attack of an air unit destroys the feature.</para>
    /// <para>When to use: By <see cref="Launch"/>.</para>
    /// <para>Expected outcome: The state without the destroyed features and the counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="target">The target hex.</param>
    private static Counts RollTarget(CombatLedger ledger, HexCell target)
    {
        int threshold = CombatValues.Attack(UnitType.Air);
        HashSet<HexCell> fortified = ledger.State.FortifiedCells.TryGetValue(target, out ImmutableSortedSet<HexCell>? held) ? [.. held] : [];
        var counts = new Counts();
        foreach (HexCell cell in CellFeatures.Of(ledger.Map, target).Union(fortified).Order())
        {
            if (fortified.Contains(cell))
            {
                counts.FortificationsBefore++;
                if (ledger.Dice.Roll().Face <= threshold)
                {
                    ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(target, ledger.State.FortifiedCells[target].Remove(cell)) };
                    counts.FortificationsDestroyed++;
                    ledger.FortificationsLost[target] = ledger.FortificationsLost.GetValueOrDefault(target) + 1;
                }

                continue;
            }

            TacticalFeatures features = CellFeatures.Now(ledger.Map, ledger.State, cell);
            bool urban = features.IsUrban && Hit(ledger, threshold, counts, c => c.UrbanBefore++, c => c.UrbanDestroyed++);
            bool airport = features.IsAirport && Hit(ledger, threshold, counts, c => c.AirportsBefore++, c => c.AirportsDestroyed++);
            bool seaport = features.IsSeaport && Hit(ledger, threshold, counts, c => c.SeaportsBefore++, c => c.SeaportsDestroyed++);
            if (urban || airport || seaport)
            {
                ledger.State = InfrastructureDamage.Destroy(ledger.Map, ledger.State, cell, new TacticalFeatures(urban, airport, seaport));
            }
        }

        return counts;
    }

    /// <summary>Counts a feature and rolls for it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the three rolls of a cell in one shape.</para>
    /// <para>When to use: By <see cref="RollTarget"/>.</para>
    /// <para>Expected outcome: True when the feature was destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="threshold">The number to roll at or below.</param>
    /// <param name="counts">The counts.</param>
    /// <param name="before">Counts the feature.</param>
    /// <param name="destroyed">Counts the destruction.</param>
    private static bool Hit(CombatLedger ledger, int threshold, Counts counts, Action<Counts> before, Action<Counts> destroyed)
    {
        before(counts);
        if (ledger.Dice.Roll().Face > threshold)
        {
            return false;
        }

        destroyed(counts);
        return true;
    }

    /// <summary>Adds one infrastructure loss for each type with a count above zero.</summary>
    /// <remarks>
    /// <para>Purpose: In the order city, airport, seaport. The number of lost air units goes on the airport's row.</para>
    /// <para>When to use: By <see cref="Launch"/>.</para>
    /// <para>Expected outcome: Up to three rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="by">The launcher.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="counts">The counts.</param>
    /// <param name="airUnits">The air units lost.</param>
    private static void AddInfrastructureLosses(CombatLedger ledger, Owner by, HexCell target, Counts counts, int airUnits)
    {
        if (counts.UrbanDestroyed > 0)
        {
            ledger.InfrastructureLosses.Add(new InfrastructureLoss(target, StrikeTarget.Urban, counts.UrbanDestroyed, 0, by) { FromMissile = true });
        }

        if (counts.AirportsDestroyed > 0)
        {
            ledger.InfrastructureLosses.Add(new InfrastructureLoss(target, StrikeTarget.Airport, counts.AirportsDestroyed, airUnits, by) { FromMissile = true });
        }

        if (counts.SeaportsDestroyed > 0)
        {
            ledger.InfrastructureLosses.Add(new InfrastructureLoss(target, StrikeTarget.Seaport, counts.SeaportsDestroyed, 0, by) { FromMissile = true });
        }
    }

    /// <summary>The counts of one launch.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the before and destroyed counts while the dice roll.</para>
    /// <para>When to use: Inside this class.</para>
    /// <para>Expected outcome: Counts at zero that grow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Counts
    {
        /// <summary>Urban cells before.</summary>
        public int UrbanBefore;

        /// <summary>Urban cells destroyed.</summary>
        public int UrbanDestroyed;

        /// <summary>Airports before.</summary>
        public int AirportsBefore;

        /// <summary>Airports destroyed.</summary>
        public int AirportsDestroyed;

        /// <summary>Seaports before.</summary>
        public int SeaportsBefore;

        /// <summary>Seaports destroyed.</summary>
        public int SeaportsDestroyed;

        /// <summary>Fortified cells before.</summary>
        public int FortificationsBefore;

        /// <summary>Fortifications destroyed.</summary>
        public int FortificationsDestroyed;
    }
}
