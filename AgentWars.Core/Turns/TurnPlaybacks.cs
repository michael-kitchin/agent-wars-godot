using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Builds what a seat, or every side, may watch of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: The client replays a turn from this description, so it must hold nothing the seat could not see. A move's two ends are judged by two perspectives, the start before the turn and the end after it, because a hex that came into sight only after the turn must not reveal who stood there before. Fire and flights start before anybody moves, so their origin depends on the perspective before. The rules are the table in <c>doc/multiplayer-v1.md</c>.</para>
/// <para>When to use: By <see cref="StrategicTurn"/>, once for each seat and once for the full playback.</para>
/// <para>Expected outcome: Immutable playbacks. Building them reads results only, draws no random number and changes no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnPlaybacks
{
    /// <summary>Builds the playback of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the hiding rules for a seat.</para>
    /// <para>When to use: After the reports of the turn are built.</para>
    /// <para>Expected outcome: A playback with nothing in it that the seat may not know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="before">The state before the turn.</param>
    /// <param name="after">The state after the turn.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="report">The seat's combat report, which names the losses and launches it may know.</param>
    public static TurnPlayback For(GameMap map, CombatLedger ledger, MatchState before, MatchState after, SeatId seat, CombatReport report)
    {
        GameLog.Debug("Building the playback of {0}", seat);
        Owner me = Owner.Of(seat);
        SeatPerspective seenBefore = SeatPerspective.For(map, before, seat);
        SeatPerspective seenAfter = SeatPerspective.For(map, after, seat);
        HashSet<HexCell> fought = CombatReports.FoughtCells(ledger, before, after, me);
        bool Seen(HexCell cell) => seenBefore.Visible.Contains(cell) || seenAfter.Visible.Contains(cell) || fought.Contains(cell);
        bool SeenBefore(HexCell cell) => seenBefore.Visible.Contains(cell);
        HashSet<(UnitId Unit, HexCell Cell)> knownAfter = [.. seenAfter.Units.Select(unit => (unit.Id, unit.Cell))];
        ImmutableArray<PlaybackLoss> losses = LossRows(ledger, [.. report.OwnLosses, .. report.EnemyLosses]);
        knownAfter.UnionWith(losses.Select(loss => (loss.Unit, loss.Cell)));
        HashSet<UnitId> knownUnits = [.. seenBefore.Units.Select(unit => unit.Id), .. knownAfter.Select(row => row.Unit)];
        bool KnowsStart(UnitMoveRecord move) => SeenBefore(move.From) && knownUnits.Contains(move.Unit);
        HashSet<UnitId> movedOn = [.. ledger.UnitMoves.Where(KnowsStart).Select(move => move.Unit)];

        ImmutableArray<PlaybackFlight> flights = Flights(ledger, me, Seen, SeenBefore, (knownAfter, movedOn), out HashSet<int> shownDice);
        return new TurnPlayback(before.TurnNumber)
        {
            Launches = [.. report.MissileStrikes.Select(strike => new PlaybackLaunch(strike.Owner, strike.Owner == me ? strike.From : null, strike.Target))],
            Flights = flights,
            Shots = Shots(ledger, me, Seen, SeenBefore),
            Moves = Moves(ledger, me, Seen, KnowsStart, knownAfter),
            Losses = losses,
            AirDice = [.. ledger.AirDice.Where((die, index) => AirDieShown(die, index, me, Seen, shownDice))],
            RangedDice = [.. ledger.RangedDice.Where(die => die.Owner == me || SeenBefore(die.Cell))],
            MeleeDice = [.. ledger.MeleeDice.Where(die => die.Owner == me || Seen(die.Cell))],
            UnseenBattles = UnseenBattles.For(map, ledger, Seen, me),
        };
    }

    /// <summary>Builds the playback that hides nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Observers of every side watch the whole turn.</para>
    /// <para>When to use: After the reports of the turn are built.</para>
    /// <para>Expected outcome: Every row of the ledger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="before">The state before the turn.</param>
    public static TurnPlayback Full(CombatLedger ledger, MatchState before) =>
        new(before.TurnNumber)
        {
            Launches = [.. ledger.Launches.Select(launch => new PlaybackLaunch(launch.Owner, launch.From, launch.Target))],
            Flights = [.. ledger.Flights.Select(flight => new PlaybackFlight(flight.Unit, flight.Owner, flight.From, flight.To, flight.Returns, flight.Landed) { Aboard = flight.Aboard })],
            Shots = MergeShots([.. ledger.Shots.Select(shot => new PlaybackShot(shot.Owner, shot.From, shot.To, shot.FromAir))]),
            Moves = [.. ledger.UnitMoves.Select(move => new PlaybackMove(move.Unit, move.Owner, move.From, move.To, move.Path) { Carrier = move.Carrier })],
            Losses = LossRows(ledger, ledger.Losses),
            AirDice = [.. ledger.AirDice],
            RangedDice = [.. ledger.RangedDice],
            MeleeDice = [.. ledger.MeleeDice],
        };

    /// <summary>Places each loss in the stage that ended with it.</summary>
    /// <remarks>
    /// <para>Purpose: A loss belongs to the first stage whose count covers its index in the ledger. A loss past the last count, such as an air unit that lost its base, belongs to melee.</para>
    /// <para>When to use: By <see cref="For"/> and <see cref="Full"/>.</para>
    /// <para>Expected outcome: The chosen losses, in the order that they happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="chosen">The losses to describe.</param>
    private static ImmutableArray<PlaybackLoss> LossRows(CombatLedger ledger, IEnumerable<UnitLoss> chosen)
    {
        Dictionary<UnitId, int> index = [];
        for (int position = 0; position < ledger.Losses.Count; position++)
        {
            index.TryAdd(ledger.Losses[position].Unit, position);
        }

        return
        [
            .. chosen.Where(loss => index.ContainsKey(loss.Unit))
                .Select(loss => (Loss: loss, Index: index[loss.Unit]))
                .OrderBy(row => row.Index)
                .Select(row => new PlaybackLoss(StageOf(ledger, row.Index), row.Loss.Unit, row.Loss.Owner, row.Loss.Cell)),
        ];
    }

    /// <summary>Finds the stage of a loss by its index.</summary>
    /// <remarks>
    /// <para>Purpose: The stage ends were stored as loss counts.</para>
    /// <para>When to use: By <see cref="LossRows"/>.</para>
    /// <para>Expected outcome: The first stage whose count is above the index, or melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="index">The loss's index.</param>
    private static PlaybackStage StageOf(CombatLedger ledger, int index)
    {
        foreach ((PlaybackStage stage, int count) in ledger.StageEnds)
        {
            if (count > index)
            {
                return stage;
            }
        }

        return PlaybackStage.Melee;
    }

    /// <summary>Lists the moves that the seat may watch.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the two-perspective rule to each end of every move of another owner. The start is the hex where the unit stood when the stage began, which an air drop may have changed since the turn opened, so it is judged by that hex, and only for a unit that the seat saw before or after the turn. The carrier is sent for own units only.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: Own moves whole, other moves with unknown ends null, and none when neither end is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="me">The seat's owner.</param>
    /// <param name="seen">Whether the seat knows what happened in a hex.</param>
    /// <param name="knowsStart">Whether the seat may know where a move of another owner started.</param>
    /// <param name="knownAfter">The units in the perspective after the turn and those whose loss is sent, each with its hex.</param>
    private static ImmutableArray<PlaybackMove> Moves(CombatLedger ledger, Owner me, Func<HexCell, bool> seen, Func<UnitMoveRecord, bool> knowsStart, HashSet<(UnitId Unit, HexCell Cell)> knownAfter)
    {
        ImmutableArray<PlaybackMove>.Builder rows = ImmutableArray.CreateBuilder<PlaybackMove>();
        foreach (UnitMoveRecord move in ledger.UnitMoves)
        {
            if (move.Owner == me)
            {
                rows.Add(new PlaybackMove(move.Unit, move.Owner, move.From, move.To, move.Path) { Carrier = move.Carrier });
                continue;
            }

            bool fromKnown = knowsStart(move);
            bool toKnown = knownAfter.Contains((move.Unit, move.To));
            if (!fromKnown && !toKnown)
            {
                continue;
            }

            bool pathShown = fromKnown && toKnown && move.Path.All(seen);
            rows.Add(new PlaybackMove(move.Unit, move.Owner, fromKnown ? move.From : null, toKnown ? move.To : null, pathShown ? move.Path : []));
        }

        return rows.ToImmutable();
    }

    /// <summary>Lists the flights that the seat may watch.</summary>
    /// <remarks>
    /// <para>Purpose: A flight shows when its target is seen. Its origin, unit and owner show only when the origin was seen before the turn. Another side's infantry shows as landed when the seat knows it there after the turn. Infantry that moved on from the target shows as landed only when the seat may know the start of that move. Who was aboard is sent for own flights only.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The rows, and the indexes of the air dice whose strike is shown with its origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="me">The seat's owner.</param>
    /// <param name="seen">Whether the seat knows what happened in a hex.</param>
    /// <param name="seenBefore">Whether the hex was visible before the turn.</param>
    /// <param name="known">The units in the perspective after the turn and those whose loss is sent, each with its hex, and the units whose move has a start that the seat may know.</param>
    /// <param name="shownDice">Receives the indexes of the attack dice that may be sent.</param>
    private static ImmutableArray<PlaybackFlight> Flights(CombatLedger ledger, Owner me, Func<HexCell, bool> seen, Func<HexCell, bool> seenBefore, (HashSet<(UnitId Unit, HexCell Cell)> After, HashSet<UnitId> MovedOn) known, out HashSet<int> shownDice)
    {
        shownDice = [];
        ImmutableArray<PlaybackFlight>.Builder rows = ImmutableArray.CreateBuilder<PlaybackFlight>();
        foreach (FlightRecord flight in ledger.Flights)
        {
            bool own = flight.Owner == me;
            if (!own && !seen(flight.To))
            {
                continue;
            }

            bool originKnown = own || seenBefore(flight.From);
            if (originKnown && flight.AttackDie is { } die)
            {
                shownDice.Add(die);
            }

            ImmutableArray<UnitId> landed = own ? flight.Landed : [.. flight.Landed.Where(unit => known.After.Contains((unit, flight.To)) || known.MovedOn.Contains(unit))];
            rows.Add(new PlaybackFlight(originKnown ? flight.Unit : null, originKnown ? flight.Owner : null, originKnown ? flight.From : null, flight.To, flight.Returns, landed) { Aboard = own ? flight.Aboard : [] });
        }

        return rows.ToImmutable();
    }

    /// <summary>Lists the shots that the seat may watch.</summary>
    /// <remarks>
    /// <para>Purpose: A shot shows when its target is seen, or for return fire when the attacker's hex was seen before. A shot from a hex that was not seen before has no origin and no owner, and all of them at one hex are one row, so their number is not told.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The rows, with one line for each pair of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="me">The seat's owner.</param>
    /// <param name="seen">Whether the seat knows what happened in a hex.</param>
    /// <param name="seenBefore">Whether the hex was visible before the turn.</param>
    private static ImmutableArray<PlaybackShot> Shots(CombatLedger ledger, Owner me, Func<HexCell, bool> seen, Func<HexCell, bool> seenBefore)
    {
        List<PlaybackShot> rows = [];
        foreach (ShotRecord shot in ledger.Shots)
        {
            bool shown = shot.IsReturnFire ? seenBefore(shot.To) : shot.Owner == me || seen(shot.To);
            if (!shown)
            {
                continue;
            }

            bool originKnown = shot.Owner == me || seenBefore(shot.From);
            rows.Add(originKnown ? new PlaybackShot(shot.Owner, shot.From, shot.To, shot.FromAir) : new PlaybackShot(null, null, shot.To, false));
        }

        return MergeShots(rows);
    }

    /// <summary>Merges shots over the same pair of hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws one line for each pair of hexes, dashed only when every shot over the pair was fired by air units.</para>
    /// <para>When to use: By <see cref="For"/> and <see cref="Full"/>.</para>
    /// <para>Expected outcome: The first row of each pair, in order, with the air mark combined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The shots.</param>
    private static ImmutableArray<PlaybackShot> MergeShots(List<PlaybackShot> rows)
    {
        List<PlaybackShot> merged = [];
        foreach (PlaybackShot row in rows)
        {
            int found = merged.FindIndex(candidate => candidate.Owner == row.Owner && candidate.From == row.From && candidate.To == row.To);
            if (found < 0)
            {
                merged.Add(row);
            }
            else
            {
                merged[found] = merged[found] with { FromAir = merged[found].FromAir && row.FromAir };
            }
        }

        return [.. merged];
    }

    /// <summary>Tells whether an air die may be sent.</summary>
    /// <remarks>
    /// <para>Purpose: The die of a strike's attack names the striker's owner but carries only the target's hex, so it shows only with its flight's origin or to its owner. Any other air die shows when its hex is seen.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: True when the die may go out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="die">The die.</param>
    /// <param name="index">Its index in the air dice.</param>
    /// <param name="me">The seat's owner.</param>
    /// <param name="seen">Whether the seat knows what happened in a hex.</param>
    /// <param name="shownDice">The attack dice whose flight is shown with its origin.</param>
    private static bool AirDieShown(DieRoll die, int index, Owner me, Func<HexCell, bool> seen, HashSet<int> shownDice) =>
        die.Kind == DieRollKind.AirStrike ? die.Owner == me || shownDice.Contains(index) : die.Owner == me || seen(die.Cell);
}
