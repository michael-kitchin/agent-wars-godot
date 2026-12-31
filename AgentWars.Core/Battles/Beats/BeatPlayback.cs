using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>One march as a viewer plays it back.</summary>
/// <remarks>
/// <para>Purpose: Names where a sub-unit started and stopped and the cells it crossed.</para>
/// <para>When to use: In <see cref="BeatPlayback"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The sub-unit.</param>
/// <param name="From">Where it started.</param>
/// <param name="To">Where it stopped.</param>
/// <param name="Path">The cells it crossed, from start to stop, or null when only the ends are known.</param>
public readonly record struct PlaybackMarch(SubUnitId Unit, HexCell From, HexCell To, ImmutableArray<HexCell>? Path);

/// <summary>What a viewer needs to play back one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTacticalCombatPlaybackFields</c> and <c>buildSeatPlaybackMoves</c> in the shape of the strategic turn's playback: the marches, the shots, the flights, the losses and the dice, with battle cells. It holds no timing and is not yet cut for a viewer.</para>
/// <para>When to use: After a beat is resolved, to hand to the viewers of the battle.</para>
/// <para>Expected outcome: An immutable value. A list that nothing filled is empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BeatPlayback
{
    /// <summary>The lead's marches and ferries.</summary>
    public ImmutableArray<PlaybackMarch> LeadMoves { get; init; } = [];

    /// <summary>The opposing party's marches and ferries.</summary>
    public ImmutableArray<PlaybackMarch> OpposingMoves { get; init; } = [];

    /// <summary>The cells that ranged attacks targeted, once each.</summary>
    public ImmutableArray<HexCell> RangedCombatCells { get; init; } = [];

    /// <summary>The targeted cells where a sub-unit was lost.</summary>
    public ImmutableArray<HexCell> RangedCasualtyCells { get; init; } = [];

    /// <summary>The sub-units lost to ranged fire, return fire and air strikes before the melee.</summary>
    public ImmutableArray<SubUnit> RangedRemoved { get; init; } = [];

    /// <summary>The lines of the shots.</summary>
    public ImmutableArray<ShotLine> ShotLines { get; init; } = [];

    /// <summary>The kills by direct fire.</summary>
    public ImmutableArray<BattleKill> KillsByDirectFire { get; init; } = [];

    /// <summary>The kills by return fire, anti-air shots included.</summary>
    public ImmutableArray<BattleKill> KillsByReturnFire { get; init; } = [];

    /// <summary>The kills by air strike.</summary>
    public ImmutableArray<BattleKill> KillsByAirStrike { get; init; } = [];

    /// <summary>The kills in the melee.</summary>
    public ImmutableArray<BattleKill> KillsByMelee { get; init; } = [];

    /// <summary>The infrastructure that was destroyed.</summary>
    public ImmutableArray<AgentWars.Core.Battles.Air.InfrastructureEvent> Infrastructure { get; init; } = [];

    /// <summary>The fortification reports.</summary>
    public ImmutableArray<FortificationReport> Fortifications { get; init; } = [];

    /// <summary>How many air strikes were tried.</summary>
    public int AirStrikeAttempts { get; init; }

    /// <summary>The flights of the air strikes.</summary>
    public ImmutableArray<AirStrikeMove> StrikeMoves { get; init; } = [];

    /// <summary>The flights of the air drops.</summary>
    public ImmutableArray<AirDropMove> DropMoves { get; init; } = [];

    /// <summary>The cells that air strikes hit.</summary>
    public ImmutableArray<HexCell> StrikeCells { get; init; } = [];

    /// <summary>The cells where an air strike cost a sub-unit.</summary>
    public ImmutableArray<HexCell> AirCasualtyCells { get; init; } = [];

    /// <summary>The air units that the air phase removed.</summary>
    public ImmutableArray<SubUnit> AirRemoved { get; init; } = [];

    /// <summary>The cells where the melee was fought.</summary>
    public ImmutableArray<HexCell> MeleeCombatCells { get; init; } = [];

    /// <summary>The cells where the melee cost a sub-unit.</summary>
    public ImmutableArray<HexCell> MeleeCasualtyCells { get; init; } = [];

    /// <summary>The sub-units that the melee removed.</summary>
    public ImmutableArray<SubUnit> MeleeRemoved { get; init; } = [];

    /// <summary>The dice of the air phase.</summary>
    public ImmutableArray<DieRoll> AirDice { get; init; } = [];

    /// <summary>The dice of the ranged phase.</summary>
    public ImmutableArray<DieRoll> RangedDice { get; init; } = [];

    /// <summary>The dice of the melee.</summary>
    public ImmutableArray<DieRoll> MeleeDice { get; init; } = [];

    /// <summary>The steps that sub-units lost and survived: the fire's rows, then the melee's.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit that is hit and stays has no removal row, so this is how a client and a commander learn of it.</para>
    /// <para>When to use: When a beat is shown, reported or judged.</para>
    /// <para>Expected outcome: Empty with step losses off and for a beat stored before there were such rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnitDamage> Damaged { get; init; } = [];

    /// <summary>Whether the lead gave ranged or air orders.</summary>
    public bool LeadFired { get; init; }

    /// <summary>Whether the opposing party gave ranged or air orders.</summary>
    public bool OpposingFired { get; init; }

    /// <summary>Lists the kills that a strategic-style turn update shows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalKillEdgesForStrategicStyleTurnUpdate</c>: direct fire, return fire and melee, and never air strikes, which the playback shows on their own.</para>
    /// <para>When to use: When a battle's turn is summed up like a strategic one.</para>
    /// <para>Expected outcome: The edges in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleKill> KillEdgesForTurnUpdate => [.. KillsByDirectFire, .. KillsByReturnFire, .. KillsByMelee];

    /// <summary>Cuts a march path at the cell where the sub-unit stopped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>clipTacticalMarchPathToDestination</c>.</para>
    /// <para>When to use: When a march is added to the playback.</para>
    /// <para>Expected outcome: The prefix up to the destination, or null when it has fewer than two cells or does not reach it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="destination">Where the sub-unit stopped.</param>
    /// <param name="prefix">The cells along the planned path.</param>
    public static ImmutableArray<HexCell>? Clip(HexCell destination, ImmutableArray<HexCell>? prefix)
    {
        if (prefix is not { Length: >= 2 } cells)
        {
            return null;
        }

        int index = cells.IndexOf(destination);
        if (index >= 0)
        {
            ImmutableArray<HexCell> clipped = cells[..(index + 1)];
            return clipped.Length >= 2 ? clipped : null;
        }

        return cells[^1] == destination ? cells : null;
    }

    /// <summary>Builds the playback of a resolved beat.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the marches, shots, flights, losses and dice that the phases of a beat recorded.</para>
    /// <para>When to use: After <see cref="BattleBeat.Resolve(AgentWars.Core.Maps.GameMap, MatchState, IReadOnlyList{ValueTuple{AgentWars.Core.Seats.SeatId, BeatOrders}}, AgentWars.Core.Randomness.IRandomSources)"/> succeeded.</para>
    /// <para>Expected outcome: The playback.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="before">The battle before the beat.</param>
    /// <param name="attempt">The resolved beat.</param>
    public static BeatPlayback Build(BattleContext before, BeatAttempt attempt)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(attempt);
        BeatResult result = attempt.Result ?? throw new ArgumentException("The beat was refused.", nameof(attempt));
        GameLog.Debug("Building the playback of beat {0} of battle {1}", before.Battle.Beat, before.Battle.Id);
        Owner lead = before.Battle.Parties.Lead;
        bool twoParty = before.Battle.Parties.Shape == BattleShape.TwoParty;
        ImmutableArray<HexCell> targets = [.. attempt.Lead.Ranged.Concat(attempt.Opposing.Ranged).Select(row => row.Target).Distinct()];
        ImmutableArray<SubUnit> removed = [.. result.Fire.Removed, .. result.FerryRemoved];
        HashSet<HexCell> casualtyCells = [.. removed.Select(unit => unit.Cell)];
        return new BeatPlayback
        {
            LeadMoves = twoParty ? MarchesOfSeat(before, attempt.Lead, result.AfterMovement, owner => owner == lead) : MarchesOfLead(before, attempt, result.AfterMovement, lead),
            OpposingMoves = MarchesOfSeat(before, attempt.Opposing, result.AfterMovement, owner => twoParty ? owner == before.Battle.Parties.Opposing : owner != lead),
            RangedCombatCells = targets,
            RangedCasualtyCells = [.. targets.Where(casualtyCells.Contains)],
            RangedRemoved = removed,
            ShotLines = result.Fire.ShotLines,
            KillsByDirectFire = result.Fire.KillsByDirectFire,
            KillsByReturnFire = result.Fire.KillsByReturnFire,
            KillsByAirStrike = result.Fire.KillsByAirStrike,
            KillsByMelee = result.Melee.Kills,
            Infrastructure = result.Fire.Infrastructure,
            Fortifications = result.Fire.Fortifications,
            AirStrikeAttempts = result.Fire.AirStrikeAttempts,
            StrikeMoves = result.Fire.StrikeMoves,
            DropMoves = result.Fire.DropMoves,
            StrikeCells = result.Fire.StrikeCells,
            AirCasualtyCells = result.Fire.AirCasualtyCells,
            AirRemoved = result.Fire.AirPhaseRemoved,
            MeleeCombatCells = result.Melee.CombatCells,
            MeleeCasualtyCells = result.Melee.CasualtyCells,
            MeleeRemoved = result.Melee.Removed,
            AirDice = result.Fire.AirDice,
            RangedDice = result.Fire.RangedDice,
            MeleeDice = result.Melee.Dice,
            Damaged = [.. result.Fire.Damaged, .. result.Melee.Damaged],
            LeadFired = !attempt.Lead.Ranged.IsEmpty || !attempt.Lead.Strikes.IsEmpty,
            OpposingFired = !attempt.Opposing.Ranged.IsEmpty || !attempt.Opposing.Strikes.IsEmpty,
        };
    }

    /// <summary>Lists the lead's marches and ferries as they were played.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the human's slice of the playback: a march that moved, with its clipped path, and a ferry that changed the cell of an air unit.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The marches in the order of the legs, then the ferries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The battle before the beat.</param>
    /// <param name="attempt">The beat.</param>
    /// <param name="moved">The battle after both marches.</param>
    /// <param name="lead">The lead.</param>
    private static ImmutableArray<PlaybackMarch> MarchesOfLead(BattleContext before, BeatAttempt attempt, Battle moved, Owner lead)
    {
        ImmutableArray<PlaybackMarch>.Builder rows = ImmutableArray.CreateBuilder<PlaybackMarch>();
        foreach (MarchLeg leg in attempt.Legs)
        {
            if (moved.SubUnits.FirstOrDefault(unit => unit.Id == leg.Unit) is { } after && after.Cell == leg.From)
            {
                continue;
            }

            rows.Add(new PlaybackMarch(leg.Unit, leg.From, leg.Stop, Clip(leg.Stop, leg.Path)));
        }

        rows.AddRange(Ferries(attempt.Lead, moved, owner => owner == lead));
        return rows.ToImmutable();
    }

    /// <summary>Lists the marches and ferries of a party that plays by its draft, as they were played.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildSeatPlaybackMoves</c>: each march that changed a sub-unit's cell, with the path planned from the cell it left.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The marches in the order of the orders, then the ferries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The battle before the beat.</param>
    /// <param name="moved">The battle after both marches.</param>
    /// <param name="orders">The party's orders.</param>
    /// <param name="isMover">Whether an owner is the party that is played.</param>
    private static ImmutableArray<PlaybackMarch> MarchesOfSeat(BattleContext before, BeatOrders orders, Battle moved, Func<Owner, bool> isMover)
    {
        ImmutableArray<PlaybackMarch>.Builder rows = ImmutableArray.CreateBuilder<PlaybackMarch>();
        var cache = new MarchPlanCache();
        foreach (BeatMove order in orders.Moves)
        {
            if (before.Find(order.Unit) is not { } unit || !isMover(unit.Owner) || unit.Cell == order.To)
            {
                continue;
            }

            HexCell to = moved.SubUnits.FirstOrDefault(row => row.Id == order.Unit)?.Cell ?? order.To;
            if (unit.Cell == to)
            {
                continue;
            }

            UnitType moveType = EnterCosts.MovesAs(unit);
            MarchQuery query = MovementOutcomes.QueryOf(before, unit, moveType, MarchSet.ForMover(before.Battle, before.Cells, unit.Owner, unit.Cell), order.To);
            ImmutableArray<HexCell>? path = query.Budget > 0 ? Clip(to, MarchStops.FirstStop(before.Battle, before.Terrain, cache, query).Prefix) : null;
            rows.Add(new PlaybackMarch(order.Unit, unit.Cell, to, path));
        }

        rows.AddRange(Ferries(orders, moved, isMover));
        return rows.ToImmutable();
    }

    /// <summary>Lists the air units that ferried to another cell.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry is a move with no path, from the cell the unit held after the marches.</para>
    /// <para>When to use: By the two move builders.</para>
    /// <para>Expected outcome: One row per air unit that changes cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The party's orders.</param>
    /// <param name="moved">The battle after both marches.</param>
    /// <param name="isMover">Whether an owner is the party that is played.</param>
    private static IEnumerable<PlaybackMarch> Ferries(BeatOrders orders, Battle moved, Func<Owner, bool> isMover)
    {
        foreach (BeatFerry ferry in orders.Ferries)
        {
            if (moved.SubUnits.FirstOrDefault(row => row.Id == ferry.Unit) is { Type: UnitType.Air } unit && isMover(unit.Owner) && unit.Cell != ferry.Destination)
            {
                yield return new PlaybackMarch(ferry.Unit, unit.Cell, ferry.Destination, null);
            }
        }
    }
}
