using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Host.Sessions;

/// <summary>The match that the host session plays: the map, the state and the random sources.</summary>
/// <remarks>
/// <para>Purpose: The only class that changes the match state. It applies edits, checks moves, resolves turns and builds views, and it knows nothing of connections or commitments, which the session keeps.</para>
/// <para>When to use: Make one for each session, and call it from the session's loop only.</para>
/// <para>Expected outcome: A state that moves from planning through resolution to the next turn, and ends once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostedMatch
{
    /// <summary>The settings every hosted match has.</summary>
    /// <remarks>
    /// <para>Purpose: The session takes no settings, so every match is small, has fog of war and ends when one side is left or the host's turn limit passes.</para>
    /// <para>When to use: When the opening state is built.</para>
    /// <para>Expected outcome: Small size, last side standing, fog on, and every bonus low from January.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly MatchSettings Settings = new(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true)
    {
        Bonuses = MatchBonuses.Default,
    };

    /// <summary>The match's map.</summary>
    /// <remarks>
    /// <para>Purpose: Every rule and every view needs it, and it never changes.</para>
    /// <para>When to use: Passed to the rules and handed to commanders.</para>
    /// <para>Expected outcome: The map the session was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The random sources of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies every draw in the reference's order, so the seed replays a match.</para>
    /// <para>When to use: Only turn resolution draws from it.</para>
    /// <para>Expected outcome: The sources the session was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly IRandomSources _random;

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat a home in the map's order and its opening units.</para>
    /// <para>When to use: Once, when the session is made.</para>
    /// <para>Expected outcome: A match on turn 1 in the planning phase.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seats">The seats, whose kinds and nicknames the match takes.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources.</param>
    /// <exception cref="ArgumentException">The map does not take that many seats.</exception>
    public HostedMatch(GameMap map, SeatList seats, uint seed, IRandomSources random)
        : this(map, OpeningState(map, seats, seed, random), random)
    {
    }

    /// <summary>Continues a match from a state that is already set up.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test, and later a saved match, start from any state of this map.</para>
    /// <para>When to use: Only from tests and from the constructor above.</para>
    /// <para>Expected outcome: A match in the given state.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to continue from.</param>
    /// <param name="random">The random sources.</param>
    /// <exception cref="ArgumentNullException">The map, the state or the random sources are null.</exception>
    internal HostedMatch(GameMap map, MatchState state, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        _map = map;
        _random = random;
        State = state;
    }

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat a home in the map's order and its opening units.</para>
    /// <para>When to use: By the public constructor.</para>
    /// <para>Expected outcome: A match on turn 1 in the planning phase.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seats">The seats, whose kinds and nicknames the match takes.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="random">The random sources.</param>
    /// <exception cref="ArgumentException">The map does not take that many seats.</exception>
    private static MatchState OpeningState(GameMap map, SeatList seats, uint seed, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(seats);
        GameLog.Debug("Opening a match on {0} with {1} seats", map.Profile.Id, seats.Seats.Length);
        var request = new NewMatchRequest(Settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind, Nickname: seat.Nickname))], seed);
        return MatchSetup.Create(map, request, random);
    }

    /// <summary>The match's map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session hand the map to commanders.</para>
    /// <para>When to use: When a consultation starts.</para>
    /// <para>Expected outcome: The map of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map => _map;

    /// <summary>The whole truth of the match, which no client may see in full.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the state that only this class changes.</para>
    /// <para>When to use: Read by the session for the turn number and the phase. Never send it.</para>
    /// <para>Expected outcome: An immutable value, replaced by each edit and each resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State { get; private set; }

    /// <summary>Tells whether the match has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the session's loop.</para>
    /// <para>When to use: After each resolution.</para>
    /// <para>Expected outcome: True once the state is in its ended phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEnded => State.Phase == MatchPhase.Ended;

    /// <summary>Tells whether a seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out is not waited for, not consulted and cannot edit.</para>
    /// <para>When to use: Before waiting for, consulting or accepting a plan from a seat.</para>
    /// <para>Expected outcome: True for a seat that has not been knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsActive(SeatId seat) => State.Seats.Any(candidate => candidate.Id == seat && candidate.IsActive);

    /// <summary>Builds the view of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Enforces fog of war: a seat gets only what it may know, and a knocked-out seat gets the same projection.</para>
    /// <para>When to use: For each seat after each change it can see.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public MatchView ViewFor(SeatId seat) => MatchViewProjection.For(_map, State, seat);

    /// <summary>Applies one edit for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the edit rules and keeps the result.</para>
    /// <para>When to use: For a human's edit message and for each edit of an AI plan.</para>
    /// <para>Expected outcome: Null when the edit was applied in full, or the reason text. An edit that was only partly applied keeps the part and still gives the reason.</para>
    /// </remarks>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="edit">The edit. Null, which a faulty client or commander can send, is refused.</param>
    public string? ApplyEdit(SeatId seat, SeatEdit? edit)
    {
        if (edit is null)
        {
            GameLog.Debug("{0} sent an empty edit", seat);
            return "The edit is empty.";
        }

        GameLog.Debug("{0} edits with {1}", seat, edit.GetType().Name);
        try
        {
            EditResult result = SeatEdits.Apply(_map, State, seat, edit);
            State = result.State;
            return result.Refusal;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException or NullReferenceException)
        {
            // An edit from outside is untrusted, and a malformed one must refuse itself and not stop the match.
            GameLog.Error(exception, "An edit of {0} could not be applied", seat);
            return "That edit could not be applied.";
        }
    }

    /// <summary>Checks a human's explicit moves as a whole.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a player the reason for the first bad move, or for two moves of one unit, so the plan can be fixed.</para>
    /// <para>When to use: On a human's Ready.</para>
    /// <para>Expected outcome: Null when every move is legal and no unit has two, or the first reason.</para>
    /// </remarks>
    /// <param name="seat">The seat that moves.</param>
    /// <param name="moves">The moves.</param>
    public string? FindMoveProblem(SeatId seat, ImmutableArray<UnitMove> moves)
    {
        GameLog.Debug("Checking {0} moves of {1}", moves.Length, seat);
        return OrderRules.DuplicateMoveProblem(moves) ?? moves.Select(move => SeatEdits.CheckMove(_map, State, seat, move)).FirstOrDefault(problem => problem is not null);
    }

    /// <summary>Applies an AI seat's plan, dropping each bad row.</summary>
    /// <remarks>
    /// <para>Purpose: A faulty or hasty commander cannot stop a match or spoil its seat's whole plan. Each edit is applied in order, and then each move is kept only if it is legal and is the first for its unit.</para>
    /// <para>When to use: When an AI seat's consultation settles for the current turn.</para>
    /// <para>Expected outcome: The legal moves. Each dropped row is logged with its seat and reason and nothing more.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="edits">The planned edits.</param>
    /// <param name="moves">The planned moves.</param>
    public ImmutableArray<UnitMove> ApplyAiPlan(SeatId seat, ImmutableArray<SeatEdit> edits, ImmutableArray<UnitMove> moves)
    {
        GameLog.Debug("Applying the plan of {0}: {1} edits, {2} moves", seat, edits.Length, moves.Length);
        foreach (SeatEdit edit in edits.IsDefault ? [] : edits)
        {
            if (ApplyEdit(seat, edit) is { } refusal)
            {
                GameLog.Info("Dropped an edit of the commander of {0} on turn {1}: {2}", seat, State.TurnNumber, refusal);
            }
        }

        HashSet<UnitId> planned = [];
        List<UnitMove> kept = [];
        foreach (UnitMove move in moves.IsDefault ? [] : moves)
        {
            string? problem = planned.Contains(move.Unit) ? OrderRules.DuplicateMoveProblem([move, move]) : SeatEdits.CheckMove(_map, State, seat, move);
            if (problem is not null)
            {
                GameLog.Info("Dropped a move of the commander of {0} on turn {1}: {2}", seat, State.TurnNumber, problem);
                continue;
            }

            planned.Add(move.Unit);
            kept.Add(move);
        }

        return [.. kept];
    }

    /// <summary>Resolves the turn with the committed moves.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the strategic turn: moves, control, production, hires and the end-of-turn rules.</para>
    /// <para>When to use: When every seat that counts has committed.</para>
    /// <para>Expected outcome: The state of the next turn, or an ended match.</para>
    /// </remarks>
    /// <param name="moves">The moves of each seat that committed.</param>
    public void Resolve(IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> moves)
    {
        GameLog.Debug("Resolving turn {0}", State.TurnNumber);
        State = StrategicTurn.Resolve(State, _map, moves.ToDictionary(pair => pair.Key, pair => new OrderSet { Moves = pair.Value.IsDefault ? [] : pair.Value }), _random).State;
    }

    /// <summary>Ends the match at the host's turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the seats still in and records the end by the host.</para>
    /// <para>When to use: When the turn number passes the limit and the match has not ended.</para>
    /// <para>Expected outcome: An ended match.</para>
    /// </remarks>
    public void EndByHost()
    {
        GameLog.Debug("Ending the match at the turn limit on turn {0}", State.TurnNumber);
        State = TurnLifecycle.EndByHost(State);
    }
}
