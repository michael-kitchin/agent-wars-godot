using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The working state of one air and ranged phase.</summary>
/// <remarks>
/// <para>Purpose: Holds what the reference keeps in local variables and in its database while the phase runs: the live state, the sub-units, the ledgers and the dice.</para>
/// <para>When to use: Only by <see cref="AirRangedPhase.Run"/>.</para>
/// <para>Expected outcome: Call <see cref="Strikes"/>, <see cref="Drops"/>, <see cref="Ranged"/> and <see cref="Finish"/> once each, in that order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class AirRangedRun
{
    /// <summary>The battle and state the phase started from.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain, the area and the map stay those of the start, as in the reference.</para>
    /// <para>When to use: By <see cref="Now"/> and <see cref="Finish"/>.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleContext _start;

    /// <summary>The side whose orders run, or null for both.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's single-player and merged scopes.</para>
    /// <para>When to use: By the strike and ranged filters.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Owner? _only;

    /// <summary>The fortification soak that spends hits.</summary>
    /// <remarks>
    /// <para>Purpose: One soak serves the whole phase and reads the controller once.</para>
    /// <para>When to use: Rebase it before each call that can absorb.</para>
    /// <para>Expected outcome: Holds the absorbed tally.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FortificationSoak _soak;

    /// <summary>The dice of strikes, anti-air and counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: Logs the air dice apart from the ranged dice, on one stream.</para>
    /// <para>When to use: By strikes and drops.</para>
    /// <para>Expected outcome: Logs each roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleDice _airDice;

    /// <summary>The dice of ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: Logs the ranged dice apart from the air dice, on one stream.</para>
    /// <para>When to use: By ranged fire and shots at infrastructure.</para>
    /// <para>Expected outcome: Logs each roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleDice _rangedDice;

    /// <summary>The air casualties waiting to be flushed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>toRemove</c> set and the two air ledgers.</para>
    /// <para>When to use: By the strike loop.</para>
    /// <para>Expected outcome: Marks are cleared after each flush, ledgers keep growing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly AirCasualties _casualties = new();

    /// <summary>The steps lost in the strikes, the drops and the ranged fire of the beat.</summary>
    private readonly SubUnitHits _hits;

    /// <summary>Every sub-unit lost so far, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>removedUnits</c>.</para>
    /// <para>When to use: By every step that removes a sub-unit.</para>
    /// <para>Expected outcome: A unit logged by the air phase is not logged again by it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<SubUnit> _removed = [];

    /// <summary>The ids of the losses logged by the air phase.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>removedUnitIdsLogged</c>.</para>
    /// <para>When to use: By the flush and the cargo losses.</para>
    /// <para>Expected outcome: Each id once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SubUnitId> _logged = [];

    /// <summary>The strikes as the playback draws them.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.StrikeMoves"/>.</para>
    /// <para>When to use: By the strike loop.</para>
    /// <para>Expected outcome: One row for each recorded strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<AirStrikeMove> _strikeMoves = [];

    /// <summary>The cells the strikes aimed at.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.StrikeCells"/>.</para>
    /// <para>When to use: By the strike loop.</para>
    /// <para>Expected outcome: Each cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<HexCell> _strikeCells = [];

    /// <summary>The cells where the air phase lost a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.AirCasualtyCells"/>.</para>
    /// <para>When to use: By the flush and the drops.</para>
    /// <para>Expected outcome: Each cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<HexCell> _casualtyCells = [];

    /// <summary>The infrastructure that was destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.Infrastructure"/>.</para>
    /// <para>When to use: By strikes and ranged rubble.</para>
    /// <para>Expected outcome: One row for each destruction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<InfrastructureEvent> _events = [];

    /// <summary>The kills of direct fire.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.KillsByDirectFire"/>.</para>
    /// <para>When to use: By ranged fire.</para>
    /// <para>Expected outcome: In ledger order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<BattleKill> _byDirect = [];

    /// <summary>The kills of return fire, anti-air and drops.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.KillsByReturnFire"/>.</para>
    /// <para>When to use: By drops and ranged fire.</para>
    /// <para>Expected outcome: In ledger order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<BattleKill> _byReturn = [];

    /// <summary>The live match state.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's database.</para>
    /// <para>When to use: By every step.</para>
    /// <para>Expected outcome: Starts as the state of the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchState _live;

    /// <summary>The sub-units on the field now.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>sub</c> and <c>workBattle.subUnits</c>.</para>
    /// <para>When to use: By every step.</para>
    /// <para>Expected outcome: Starts as the sub-units of the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<SubUnit> _sub;

    /// <summary>The drops as the playback draws them.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.DropMoves"/>.</para>
    /// <para>When to use: By the drop step.</para>
    /// <para>Expected outcome: Empty until the drops ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<AirDropMove> _dropMoves = [];

    /// <summary>The losses of the air phase at the end of the drops.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.AirPhaseRemoved"/>.</para>
    /// <para>When to use: Set once by the drop step.</para>
    /// <para>Expected outcome: Empty until the drops ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<SubUnit> _airRemoved = [];

    /// <summary>The ranged lines of fire.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.ShotLines"/>.</para>
    /// <para>When to use: By the ranged step.</para>
    /// <para>Expected outcome: Empty until ranged fire was prepared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private List<ShotLine> _lines = [];

    /// <summary>How many air strikes were tried.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="AirRangedResult.AirStrikeAttempts"/>.</para>
    /// <para>When to use: By the strike loop.</para>
    /// <para>Expected outcome: Counts strikes on units and on infrastructure by air units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _attempts;

    /// <summary>Whether ranged fire changed the terrain of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>rangedTerrainMutated</c>.</para>
    /// <para>When to use: By the ranged step and <see cref="Finish"/>.</para>
    /// <para>Expected outcome: True after a ranged rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _terrainMutated;

    /// <summary>Starts a phase.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the soak controller and opens both dice on the one stream.</para>
    /// <para>When to use: Once per phase.</para>
    /// <para>Expected outcome: A run ready for <see cref="Strikes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The battle and state before the phase.</param>
    /// <param name="only">The side whose orders run, or null for both.</param>
    /// <param name="source">The combat stream.</param>
    public AirRangedRun(BattleContext start, Owner? only, IRandomSource source)
    {
        _start = start;
        _only = only;
        _live = start.State;
        _sub = start.Battle.SubUnits;
        _soak = new FortificationSoak(start);
        _hits = new SubUnitHits(start.State.Settings);
        _airDice = new BattleDice(source);
        _rangedDice = new BattleDice(source);
    }

    /// <summary>Gives the battle context as it stands now.</summary>
    /// <remarks>
    /// <para>Purpose: Every rule reads the live sub-units and the live state, and the terrain of the start.</para>
    /// <para>When to use: Before each call into a rule.</para>
    /// <para>Expected outcome: A new context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BattleContext Now() => _start with { State = _live, Battle = _start.Battle with { SubUnits = _sub } };

    /// <summary>Tells whether the phase plays the orders of a side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>airPlayerOk</c> and ranged player filter.</para>
    /// <para>When to use: For each order.</para>
    /// <para>Expected outcome: True for every side in the merged scope.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The ordered sub-unit.</param>
    private bool InScope(SubUnit unit) => _only is null || unit.Owner == _only;

    /// <summary>Spends a hit on a fortified cell when the victim's side holds it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>absorbHit</c>, over the live state.</para>
    /// <para>When to use: As the absorb callback of air strikes.</para>
    /// <para>Expected outcome: True when the hit was spent. The live state is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The sub-unit that was hit.</param>
    private bool Absorb(SubUnit victim)
    {
        _soak.Rebase(_live);
        bool spent = _soak.Absorb(victim.Owner, victim.Cell);
        _live = _soak.State;
        return spent;
    }

    /// <summary>Removes the marked sub-units and logs them.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>flushAirCasualties</c>.</para>
    /// <para>When to use: After each strike and after the loop.</para>
    /// <para>Expected outcome: Marks are cleared. Each loss is logged once, with its cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Flush()
    {
        _sub = _hits.Write(_sub);
        if (_casualties.ToRemove.Count == 0)
        {
            return;
        }

        foreach (SubUnitId id in _casualties.ToRemove.Where(id => !_logged.Contains(id)))
        {
            if (_sub.FirstOrDefault(unit => unit.Id == id) is { } row)
            {
                _logged.Add(id);
                _removed.Add(row);
                AddOnce(_casualtyCells, row.Cell);
            }
        }

        HashSet<SubUnitId> gone = [.. _casualties.ToRemove];
        _sub = [.. _sub.Where(unit => !gone.Contains(unit.Id))];
        _casualties.ClearMarks();
    }

    /// <summary>Adds a cell to a list that keeps each cell once.</summary>
    /// <remarks>
    /// <para>Purpose: A JavaScript set keeps insertion order.</para>
    /// <para>When to use: For the strike and casualty cells.</para>
    /// <para>Expected outcome: The cell is in the list once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The list.</param>
    /// <param name="cell">The cell to add.</param>
    private static void AddOnce(List<HexCell> cells, HexCell cell)
    {
        if (!cells.Contains(cell))
        {
            cells.Add(cell);
        }
    }

    /// <summary>Notes one strike for the playback.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each strike that glides out and back.</para>
    /// <para>When to use: At the end of each strike.</para>
    /// <para>Expected outcome: The row says whether the striker is still on the field, unless <paramref name="home"/> forces it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attacker">The striker, as it stood before the strike.</param>
    /// <param name="target">The struck cell.</param>
    /// <param name="home">Whether to say the striker flew home without looking.</param>
    private void NoteStrike(SubUnit attacker, HexCell target, bool? home = null) =>
        _strikeMoves.Add(new AirStrikeMove(attacker.Id, attacker.Owner, attacker.Type, attacker.Cell, target, home ?? _sub.Any(unit => unit.Id == attacker.Id)));

    /// <summary>Plays the sorted air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: The strike loop of the reference.</para>
    /// <para>When to use: First.</para>
    /// <para>Expected outcome: Losses are flushed after each strike, and once more after the loop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The orders of the phase.</param>
    public void Strikes(AirRangedOrders orders)
    {
        foreach (BeatStrike order in AirRangedPhase.Sorted(orders.Strikes, _sub))
        {
            if (_casualties.Marked(order.Unit) || _sub.FirstOrDefault(unit => unit.Id == order.Unit) is not { } attacker || !InScope(attacker))
            {
                continue;
            }

            if (order.TargetType == StrikeTarget.Units)
            {
                _attempts++;
                AddOnce(_strikeCells, order.Target);
                AirStrikeUnits.Resolve(Now(), _sub, attacker, order.Target, (_airDice, _casualties, _hits), Absorb);
                Flush();
                NoteStrike(attacker, order.Target);
                continue;
            }

            if (attacker.Type != UnitType.Air)
            {
                continue;
            }

            _attempts++;
            AddOnce(_strikeCells, order.Target);
            if (!StrikeChecks.StaysOnContestedHex(Now(), order.Target))
            {
                NoteStrike(attacker, order.Target, true);
                continue;
            }

            (_live, InfrastructureEvent? lost) = BattleInfrastructure.Strike(Now(), _live, attacker, (order.Target, order.TargetType), (_airDice, _casualties, _hits));
            if (lost is not null)
            {
                _events.Add(lost);
            }

            Flush();
            NoteStrike(attacker, order.Target);
        }

        Flush();
    }

    /// <summary>Plays the air drops.</summary>
    /// <remarks>
    /// <para>Purpose: The drop step of the reference.</para>
    /// <para>When to use: After the strikes.</para>
    /// <para>Expected outcome: Sub-units that dropped stand on their target. Aircraft shot down are logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The orders of the phase.</param>
    public void Drops(AirRangedOrders orders)
    {
        HashSet<SubUnitId> striking = [.. orders.Strikes.Select(order => order.Unit)];
        AirDropResult outcome = BattleAirDrops.Resolve(Now(), orders.Drops, striking, _airDice, _hits);
        _sub = _hits.Write(outcome.Units);
        foreach (SubUnit row in outcome.Removed.Where(row => _logged.Add(row.Id)))
        {
            _removed.Add(row);
            AddOnce(_casualtyCells, row.Cell);
        }

        _byReturn.AddRange(_casualties.ByReturnFire);
        _byReturn.AddRange(outcome.ReturnFireKills);
        _dropMoves = outcome.Moves;
        _airRemoved = [.. _removed];
    }

    /// <summary>Plays the ranged fire and the shots at infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: The ranged step of the reference: strip orders that cannot fire, split combat orders from infrastructure-only ones, fight, rubble the cells of kills, then roll the infrastructure shots.</para>
    /// <para>When to use: After the drops.</para>
    /// <para>Expected outcome: Ledgers, rubble and the soak are updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The orders of the phase.</param>
    public void Ranged(AirRangedOrders orders)
    {
        BattleContext read = Now();
        List<BeatFire> fired = [];
        foreach (BeatFire order in orders.Ranged)
        {
            if (_sub.FirstOrDefault(unit => unit.Id == order.Unit) is { } shooter && InScope(shooter)
                && FireTerrain.DirectShotPasses(read.Terrain, read.Area.CellSet, shooter.Type, MarchBudgets.Anchor(shooter, _sub), order.Target))
            {
                fired.Add(order);
            }
        }

        List<BeatFire> combat = [];
        List<BeatFire> infrastructure = [];
        foreach (BeatFire order in fired)
        {
            SubUnit shooter = _sub.First(unit => unit.Id == order.Unit);
            if (_sub.Any(unit => unit.Cell == order.Target && unit.Owner != shooter.Owner))
            {
                combat.Add(order);
            }
            else if (StrikeableInfrastructure.Holds(read, order.Target))
            {
                infrastructure.Add(order);
            }
        }

        _lines = ShotLines.Dedupe(ShotLines.Direct(fired, _sub));
        if (combat.Count > 0)
        {
            Fight(read, combat);
        }

        if (infrastructure.Count > 0)
        {
            ShootInfrastructure(infrastructure);
        }
    }

    /// <summary>Fights the combat orders and rubbles the cells where a defender died.</summary>
    /// <remarks>
    /// <para>Purpose: The combat half of the ranged step.</para>
    /// <para>When to use: By <see cref="Ranged"/> when some order has an enemy on its target.</para>
    /// <para>Expected outcome: Losses, cargo losses, kills and rubble are recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="read">The context the infrastructure rows were read from, before the fight.</param>
    /// <param name="combat">The orders with an enemy on the target.</param>
    private void Fight(BattleContext read, List<BeatFire> combat)
    {
        ImmutableArray<SubUnit> before = _sub;
        _soak.Rebase(_live);
        RangedOutcome result = BattleRangedPhase.Run(Now(), combat, (_rangedDice, _soak, _hits));
        _live = _soak.State;
        _lines = ShotLines.Dedupe([.. _lines, .. result.ShotLines]);
        HashSet<SubUnitId> shot = [.. result.Removed];
        HashSet<SubUnitId> carriers = [.. result.Removed.Where(id => before.First(unit => unit.Id == id).Type is UnitType.Naval or UnitType.Air)];
        ImmutableArray<SubUnitId> cargoLost = EmbarkedCargo.AboardAny(before, carriers);
        foreach (SubUnitId id in cargoLost.Where(id => !shot.Contains(id) && _logged.Add(id)))
        {
            _removed.Add(before.First(unit => unit.Id == id));
        }

        _removed.AddRange(result.Removed.Select(id => before.First(unit => unit.Id == id)));
        _byDirect.AddRange(result.ByDirectFire);
        _byDirect.AddRange(EmbarkedCargo.KillsForCarriers(before, result.ByDirectFire, carriers, shot));
        _byReturn.AddRange(result.ByReturnFire);
        HashSet<SubUnitId> victims = [.. shot, .. _byDirect.Select(kill => kill.Victim)];
        _byReturn.AddRange(EmbarkedCargo.KillsForCarriers(before, result.ByReturnFire, carriers, victims));
        HashSet<SubUnitId> gone = [.. shot, .. cargoLost];
        _sub = _hits.Write([.. before.Where(unit => !gone.Contains(unit.Id))]);
        List<HexCell> killedAt = [];
        foreach (BattleKill kill in result.ByDirectFire)
        {
            AddOnce(killedAt, before.First(unit => unit.Id == kill.Victim).Cell);
        }

        HashSet<HexCell> done = [];
        foreach (HexCell hex in killedAt.Where(cell => read.Area.CellSet.Contains(cell)))
        {
            Rubble(read, hex, done);
        }
    }

    /// <summary>Rubbles one cell and records the event when the cell changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>recordTacticalRangedRubble</c>, which the kill loop and the infrastructure loop share.</para>
    /// <para>When to use: For each cell of a kill and each cell a shot hit.</para>
    /// <para>Expected outcome: The cell is in <paramref name="done"/> only when it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="read">The stale context the rows were read from.</param>
    /// <param name="hex">The cell.</param>
    /// <param name="done">The cells rubbled so far in this loop.</param>
    private void Rubble(BattleContext read, HexCell hex, HashSet<HexCell> done)
    {
        if (done.Contains(hex))
        {
            return;
        }

        (_live, InfrastructureEvent? changed) = RangedRubble.Record(read, _live, hex);
        if (changed is not null)
        {
            _events.Add(changed);
            done.Add(hex);
            _terrainMutated = true;
        }
    }

    /// <summary>Rolls the shots that only aim at infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: The infrastructure-only half of the ranged step. Each shot rolls its die before the cell is checked for an earlier hit.</para>
    /// <para>When to use: By <see cref="Ranged"/> when some order has no enemy but a strikeable cell.</para>
    /// <para>Expected outcome: Hit cells are rubbled once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="infrastructure">The infrastructure-only orders.</param>
    private void ShootInfrastructure(List<BeatFire> infrastructure)
    {
        BattleContext read = Now();
        HashSet<HexCell> done = [];
        foreach (BeatFire order in infrastructure)
        {
            if (_sub.FirstOrDefault(unit => unit.Id == order.Unit) is not { } shooter)
            {
                continue;
            }

            if (_rangedDice.Roll(DieRollKind.Ranged, shooter.Owner, shooter.Type, shooter.Cell, BattleHitNumbers.Ranged(read, shooter)))
            {
                Rubble(read, order.Target, done);
            }
        }
    }

    /// <summary>Refreshes the terrain, deletes eliminated parents and builds the result.</summary>
    /// <remarks>
    /// <para>Purpose: The tail of the reference's phase.</para>
    /// <para>When to use: Last.</para>
    /// <para>Expected outcome: The terrain flags of the battle are refreshed only when something was destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AirRangedResult Finish()
    {
        Battle battle = _start.Battle with { SubUnits = _sub };
        if (_events.Count > 0 || _terrainMutated)
        {
            battle = BattleRefresh.Terrain(_start.Map, _live, battle);
        }

        (MatchState state, ImmutableArray<MatchUnit> destroyed) = ParentLoss.Sync(_live, _start.Battle.SubUnits, _sub);
        return new AirRangedResult
        {
            State = state,
            Battle = battle,
            KillsByDirectFire = [.. _byDirect],
            KillsByAirStrike = [.. _casualties.ByAirStrike],
            KillsByReturnFire = [.. _byReturn],
            Removed = [.. _removed],
            AirPhaseRemoved = _airRemoved,
            Infrastructure = [.. _events],
            Fortifications = _soak.Reports(),
            AirStrikeAttempts = _attempts,
            StrikeMoves = [.. _strikeMoves],
            DropMoves = _dropMoves,
            StrikeCells = [.. _strikeCells],
            AirCasualtyCells = [.. _casualtyCells],
            ShotLines = [.. _lines],
            AirDice = [.. _airDice.Rolls],
            RangedDice = [.. _rangedDice.Rolls],
            DestroyedParents = destroyed,
            Damaged = _hits.Damage,
        };
    }
}
