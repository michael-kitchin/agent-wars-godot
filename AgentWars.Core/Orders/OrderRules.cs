using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Fog;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Checks a whole order set for one seat.</summary>
/// <remarks>
/// <para>Purpose: Finds the first problem of a set, or keeps its legal rows and says why each other row was dropped. Order is repeated units within each list, then pairs of actions, then every row.</para>
/// <para>When to use: When a human commits a turn, and when an AI plan arrives.</para>
/// <para>Expected outcome: Reference texts, with one new text for a ferry and a drop of one unit.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or state.</para>
/// </remarks>
public static class OrderRules
{
    /// <summary>Finds a unit that has two moves in a list.</summary>
    /// <remarks>
    /// <para>Purpose: A repeated unit is a hard error, not a silent drop.</para>
    /// <para>When to use: Before the moves of one seat are checked one by one.</para>
    /// <para>Expected outcome: Null when every unit appears once, otherwise <c>Duplicate order for</c> and the label of the first repeated unit.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="moves">The moves of one seat.</param>
    public static string? DuplicateMoveProblem(IEnumerable<UnitMove> moves)
    {
        ArgumentNullException.ThrowIfNull(moves);
        return Duplicate(moves, move => move.Unit, "Duplicate order for {0}");
    }

    /// <summary>Finds the first problem of a whole set.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player why the set cannot stand.</para>
    /// <para>When to use: When a seat commits its set.</para>
    /// <para>Expected outcome: Null when the set is legal, or the first problem.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or set.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the orders.</param>
    /// <param name="orders">The set, already normalized.</param>
    public static string? FindProblem(GameMap map, MatchState state, SeatId seat, OrderSet orders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Checking the order set of {0}", seat);
        string? repeated = DuplicateMoveProblem(orders.Moves)
            ?? Duplicate(orders.RangedAttacks, order => order.Unit, "Duplicate ranged order for {0}")
            ?? Duplicate(orders.AirStrikes, order => order.Unit, "Duplicate strike order for {0}")
            ?? Duplicate(orders.Ferries, order => order.Unit, "Duplicate ferry order for {0}")
            ?? Duplicate(orders.AirDrops, order => order.Unit, "Duplicate air drop order for {0}")
            ?? Duplicate(orders.MissileLaunches, order => order.Unit, "Duplicate missile launch for {0}.")
            ?? Duplicate(orders.Boardings, order => order.Unit, "Duplicate boarding order for {0}");
        if (repeated is not null)
        {
            return repeated;
        }

        string? pair = PairProblems(orders).FirstOrDefault();
        if (pair is not null)
        {
            return pair;
        }

        SeatPerspective view = SeatPerspective.For(map, state, seat);
        string? other = orders.Moves.Select(order => SeatEdits.CheckMove(map, state, seat, order))
            .Concat(orders.RangedAttacks.Select(order => FireRules.Check(map, state, view, seat, order)))
            .Concat(orders.AirStrikes.Select(order => AirRules.Check(map, state, view, seat, order)))
            .Concat(orders.Ferries.Select(order => AirRules.Check(map, state, view, seat, order)))
            .Concat(orders.AirDrops.Select(order => AirRules.Check(map, state, seat, order)))
            .Concat(orders.MissileLaunches.Select(order => FireRules.Check(map, state, view, seat, order)))
            .FirstOrDefault(problem => problem is not null);
        return other ?? FirstBoardingProblem(map, state, seat, orders.Boardings) ?? (BoardedAndMoving(state, seat, orders.Boardings, orders.Moves).Count > 0 ? MoveRules.Embarked : null);
    }

    /// <summary>Keeps the legal rows of a set.</summary>
    /// <remarks>
    /// <para>Purpose: A faulty or hasty commander cannot spoil its whole plan. A row that fails its own check goes first, so an illegal strike never costs the unit its legal ferry. Of repeated rows the first stays. For one unit a strike stays before a drop, and a drop before a ferry.</para>
    /// <para>When to use: When an AI plan arrives.</para>
    /// <para>Expected outcome: The legal set and one problem for each dropped row.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or set.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the orders.</param>
    /// <param name="orders">The set, already normalized.</param>
    public static KeptOrders KeepLegal(GameMap map, MatchState state, SeatId seat, OrderSet orders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        GameLog.Debug("Keeping the legal rows of the order set of {0}", seat);
        SeatPerspective view = SeatPerspective.For(map, state, seat);
        List<string> problems = [];
        ImmutableArray<UnitMove> moves = Keep(orders.Moves, move => move.Unit, move => SeatEdits.CheckMove(map, state, seat, move), "Duplicate order for {0}", problems);
        ImmutableArray<RangedAttack> ranged = Keep(orders.RangedAttacks, order => order.Unit, order => FireRules.Check(map, state, view, seat, order), "Duplicate ranged order for {0}", problems);
        ImmutableArray<AirStrike> strikes = Keep(orders.AirStrikes, order => order.Unit, order => AirRules.Check(map, state, view, seat, order), "Duplicate strike order for {0}", problems);
        ImmutableArray<FerryOrder> ferries = Keep(orders.Ferries, order => order.Unit, order => AirRules.Check(map, state, view, seat, order), "Duplicate ferry order for {0}", problems);
        ImmutableArray<AirDropOrder> drops = Keep(orders.AirDrops, order => order.Unit, order => AirRules.Check(map, state, seat, order), "Duplicate air drop order for {0}", problems);
        ImmutableArray<MissileLaunch> launches = Keep(orders.MissileLaunches, order => order.Unit, order => FireRules.Check(map, state, view, seat, order), "Duplicate missile launch for {0}.", problems);

        ImmutableArray<BoardingOrder> boardings = KeepBoardings(map, state, seat, orders.Boardings, problems);
        HashSet<UnitId> contradicting = BoardedAndMoving(state, seat, boardings, moves);
        moves = [.. moves.Where(move => Allowed(!contradicting.Contains(move.Unit), MoveRules.Embarked, problems))];
        HashSet<UnitId> striking = [.. strikes.Select(order => order.Unit)];
        drops = [.. drops.Where(order => Allowed(!striking.Contains(order.Unit), $"Air unit {UnitLabels.Of(order.Unit)} cannot strike and drop in the same turn", problems))];
        HashSet<UnitId> dropping = [.. drops.Select(order => order.Unit)];
        ferries = [.. ferries.Where(order => Allowed(!striking.Contains(order.Unit), $"Air unit {UnitLabels.Of(order.Unit)} cannot strike and ferry in the same turn", problems)
            && Allowed(!dropping.Contains(order.Unit), $"Air unit {UnitLabels.Of(order.Unit)} cannot ferry and drop in the same turn", problems))];
        return new KeptOrders(
            new OrderSet { Boardings = boardings, Moves = moves, RangedAttacks = ranged, AirStrikes = strikes, Ferries = ferries, AirDrops = drops, MissileLaunches = launches },
            [.. problems]);
    }

    /// <summary>Finds the units that board and move in one plan of a seat whose moves do not unload.</summary>
    /// <remarks>
    /// <para>Purpose: A human's unit that boards stays aboard, so its move contradicts the boarding. An AI's unit boards and then leaves with its move, as in the reference.</para>
    /// <para>When to use: After the boarding rows have been checked.</para>
    /// <para>Expected outcome: The units with both rows, or none for a seat whose moves unload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="boardings">The boarding rows, or only those that were kept.</param>
    /// <param name="moves">The move rows.</param>
    private static HashSet<UnitId> BoardedAndMoving(MatchState state, SeatId seat, ImmutableArray<BoardingOrder> boardings, ImmutableArray<UnitMove> moves)
    {
        if (AshoreRules.MoveUnloads(state, Owner.Of(seat)))
        {
            return [];
        }

        HashSet<UnitId> boarding = [.. boardings.Select(order => order.Unit)];
        return [.. moves.Select(move => move.Unit).Where(boarding.Contains)];
    }

    /// <summary>Finds the first boarding order that is not legal.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding rows depend on each other, so each is checked on the state after the rows before it. Every other kind of order is checked on the state without the boardings, as the reference does.</para>
    /// <para>When to use: By <see cref="FindProblem"/>, after every other kind of order was checked.</para>
    /// <para>Expected outcome: The refusal of the first bad row, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state before the turn.</param>
    /// <param name="seat">The seat that gave the orders.</param>
    /// <param name="boardings">The rows, in the order sent.</param>
    private static string? FirstBoardingProblem(GameMap map, MatchState state, SeatId seat, ImmutableArray<BoardingOrder> boardings)
    {
        MatchState current = state;
        foreach (BoardingOrder order in boardings)
        {
            if (BoardingRules.Check(map, current, seat, order) is { } problem)
            {
                return problem;
            }

            current = BoardingRules.Board(current, order);
        }

        return null;
    }

    /// <summary>Keeps the legal boarding rows of an AI plan.</summary>
    /// <remarks>
    /// <para>Purpose: Drops a bad row with its reason, in the order sent, each row checked on the state after the kept rows before it. A row that is dropped as a duplicate never changes the running state.</para>
    /// <para>When to use: By <see cref="KeepLegal"/>.</para>
    /// <para>Expected outcome: The kept rows in the order sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state before the turn.</param>
    /// <param name="seat">The seat that gave the orders.</param>
    /// <param name="boardings">The rows, in the order sent.</param>
    /// <param name="problems">Receives the reason for each dropped row.</param>
    private static ImmutableArray<BoardingOrder> KeepBoardings(GameMap map, MatchState state, SeatId seat, ImmutableArray<BoardingOrder> boardings, List<string> problems)
    {
        HashSet<UnitId> seen = [];
        List<BoardingOrder> kept = [];
        MatchState current = state;
        foreach (BoardingOrder order in boardings)
        {
            if (seen.Contains(order.Unit))
            {
                problems.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "Duplicate boarding order for {0}", UnitLabels.Of(order.Unit)));
            }
            else if (BoardingRules.Check(map, current, seat, order) is { } problem)
            {
                problems.Add(problem);
            }
            else
            {
                seen.Add(order.Unit);
                kept.Add(order);
                current = BoardingRules.Board(current, order);
            }
        }

        return [.. kept];
    }

    /// <summary>Lists the problems of unit pairs in one set.</summary>
    /// <remarks>
    /// <para>Purpose: A unit may not strike and ferry, strike and drop, or ferry and drop in one turn.</para>
    /// <para>When to use: By <see cref="FindProblem"/>.</para>
    /// <para>Expected outcome: The texts in the order strike and ferry, strike and drop, ferry and drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The set.</param>
    private static IEnumerable<string> PairProblems(OrderSet orders)
    {
        HashSet<UnitId> ferrying = [.. orders.Ferries.Select(order => order.Unit)];
        HashSet<UnitId> dropping = [.. orders.AirDrops.Select(order => order.Unit)];
        foreach (AirStrike strike in orders.AirStrikes.Where(order => ferrying.Contains(order.Unit)))
        {
            yield return $"Air unit {UnitLabels.Of(strike.Unit)} cannot strike and ferry in the same turn";
        }

        foreach (AirStrike strike in orders.AirStrikes.Where(order => dropping.Contains(order.Unit)))
        {
            yield return $"Air unit {UnitLabels.Of(strike.Unit)} cannot strike and drop in the same turn";
        }

        foreach (FerryOrder ferry in orders.Ferries.Where(order => dropping.Contains(order.Unit)))
        {
            yield return $"Air unit {UnitLabels.Of(ferry.Unit)} cannot ferry and drop in the same turn";
        }
    }

    /// <summary>Finds the first unit that has two rows in a list.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by every kind of order.</para>
    /// <para>When to use: By <see cref="FindProblem"/>.</para>
    /// <para>Expected outcome: The text for the first repeated unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of order.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <param name="unitOf">Reads the unit of a row.</param>
    /// <param name="format">The text, with the label as its only argument.</param>
    private static string? Duplicate<T>(IEnumerable<T> rows, Func<T, UnitId> unitOf, string format)
    {
        HashSet<UnitId> seen = [];
        foreach (T row in rows)
        {
            if (!seen.Add(unitOf(row)))
            {
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, format, UnitLabels.Of(unitOf(row)));
            }
        }

        return null;
    }

    /// <summary>Keeps the legal, first rows of one list.</summary>
    /// <remarks>
    /// <para>Purpose: Drops each row that fails its check, and then each repeat, and records why.</para>
    /// <para>When to use: By <see cref="KeepLegal"/>.</para>
    /// <para>Expected outcome: The kept rows in their order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of order.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <param name="unitOf">Reads the unit of a row.</param>
    /// <param name="check">Checks one row.</param>
    /// <param name="format">The text for a repeat.</param>
    /// <param name="problems">Collects the reasons.</param>
    private static ImmutableArray<T> Keep<T>(ImmutableArray<T> rows, Func<T, UnitId> unitOf, Func<T, string?> check, string format, List<string> problems)
    {
        HashSet<UnitId> seen = [];
        List<T> kept = [];
        foreach (T row in rows)
        {
            if (check(row) is { } problem)
            {
                problems.Add(problem);
            }
            else if (!seen.Add(unitOf(row)))
            {
                problems.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, format, UnitLabels.Of(unitOf(row))));
            }
            else
            {
                kept.Add(row);
            }
        }

        return [.. kept];
    }

    /// <summary>Records a problem when a condition fails.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a filter drop a row and say why in one expression.</para>
    /// <para>When to use: By <see cref="KeepLegal"/>.</para>
    /// <para>Expected outcome: The condition.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="allowed">Whether the row may stay.</param>
    /// <param name="problem">The text when it may not.</param>
    /// <param name="problems">Collects the reasons.</param>
    private static bool Allowed(bool allowed, string problem, List<string> problems)
    {
        if (!allowed)
        {
            problems.Add(problem);
        }

        return allowed;
    }
}
