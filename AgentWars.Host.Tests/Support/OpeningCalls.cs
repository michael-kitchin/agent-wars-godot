using System.Collections.Concurrent;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.State;

namespace AgentWars.Host.Tests.Support;

/// <summary>A fake model that logs every call by seat and kind, and can hold the turn's orders calls.</summary>
/// <remarks>
/// <para>Purpose: The tests of a turn that opens with a battle need the order of the calls, the board each call saw, that no seat has two calls open at once, and a way to keep one seat's answer back.</para>
/// <para>When to use: Build one, pass <see cref="Calls"/> to a model session harness, and set <see cref="State"/> from the setup's prepare step.</para>
/// <para>Expected outcome: <see cref="Log"/> holds a "+" entry when a call starts and a "-" entry when it ends, as "kind seat", in the order they happened.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OpeningCalls
{
    /// <summary>A reply that holds the line and gives no order.</summary>
    /// <remarks>
    /// <para>Purpose: Accepted by the turn's consultation and by the beat's.</para>
    /// <para>When to use: As the answer of an orders call.</para>
    /// <para>Expected outcome: A reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>A reply that says nothing in a talk.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a talk round short.</para>
    /// <para>When to use: As the answer of a talk call.</para>
    /// <para>Expected outcome: No messages and no stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Quiet = """{"messages":[],"stances":[]}""";

    /// <summary>Guards the log and the open counts.</summary>
    /// <remarks>
    /// <para>Purpose: Calls arrive from several threads.</para>
    /// <para>When to use: Around every read and write of the lists.</para>
    /// <para>Expected outcome: Consistent snapshots.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _lock = new();

    /// <summary>The starts and ends of the calls.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Log"/>.</para>
    /// <para>When to use: Written for each call.</para>
    /// <para>Expected outcome: Entries in the order they happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<string> _log = [];

    /// <summary>The turn's orders calls with the turn and the beat the match was at when each started.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the board that a call saw.</para>
    /// <para>When to use: Written for each turn's orders call.</para>
    /// <para>Expected outcome: One entry for each call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<(int Seat, int Turn, int? Beat)> _turnCalls = [];

    /// <summary>How many calls each seat has open.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a seat that is asked twice at once.</para>
    /// <para>When to use: Changed by each call.</para>
    /// <para>Expected outcome: Never above one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<int, int> _open = [];

    /// <summary>The gates that hold a seat's turn orders call.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one seat's answer back until the test lets it go.</para>
    /// <para>When to use: Set by <see cref="Hold"/>.</para>
    /// <para>Expected outcome: A call waits on the gate of its seat, when it has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentDictionary<int, TaskCompletionSource> _gates = [];

    /// <summary>Makes a log with a fake model behind it.</summary>
    /// <remarks>
    /// <para>Purpose: Builds <see cref="Calls"/>.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A model that answers every call with no orders, once its gate is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OpeningCalls() => Calls = new FakeModelCalls(AnswerAsync);

    /// <summary>The fake model to give to the harness.</summary>
    /// <remarks>
    /// <para>Purpose: The model behind every led seat.</para>
    /// <para>When to use: As the harness's model calls.</para>
    /// <para>Expected outcome: A fake that logs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FakeModelCalls Calls { get; }

    /// <summary>The state that the seats' names are read from.</summary>
    /// <remarks>
    /// <para>Purpose: A request names its side, and the log names the seat.</para>
    /// <para>When to use: Set from the prepare step, before the session runs.</para>
    /// <para>Expected outcome: The opening state of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState? State { get; set; }

    /// <summary>The beat the battle of the opening state stands at.</summary>
    /// <remarks>
    /// <para>Purpose: A call that starts before the harness exists saw this board.</para>
    /// <para>When to use: Set from the prepare step.</para>
    /// <para>Expected outcome: The first beat of the opening battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? InitialBeat { get; set; }

    /// <summary>Reads the live state of the match, for the turn and the beat that a call saw.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the board at the moment a call starts.</para>
    /// <para>When to use: Set once the harness exists.</para>
    /// <para>Expected outcome: The turn number and the open battle's beat, or null for no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<(int Turn, int? Beat)>? Live { get; set; }

    /// <summary>Chooses the reply of a call, or leaves it to the default.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test make a seat build or hire in its plan for the turn.</para>
    /// <para>When to use: Set before the session starts.</para>
    /// <para>Expected outcome: Given the seat and the kind, the reply text, or null for the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<int, string, string?>? Reply { get; set; }

    /// <summary>Gets the log so far.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the calls.</para>
    /// <para>When to use: In a wait condition or an assertion.</para>
    /// <para>Expected outcome: A copy of the entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string> Log
    {
        get
        {
            lock (_lock)
            {
                return [.. _log];
            }
        }
    }

    /// <summary>Gets the turn's orders calls so far.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which board each call saw.</para>
    /// <para>When to use: In an assertion.</para>
    /// <para>Expected outcome: A copy of the entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<(int Seat, int Turn, int? Beat)> TurnCalls
    {
        get
        {
            lock (_lock)
            {
                return [.. _turnCalls];
            }
        }
    }

    /// <summary>Gets whether any seat had two calls open at once.</summary>
    /// <remarks>
    /// <para>Purpose: A commander must never be asked for its turn and its beat at the same time.</para>
    /// <para>When to use: In an assertion.</para>
    /// <para>Expected outcome: False in a correct session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Overlapped { get; private set; }

    /// <summary>Tells how many calls of a kind a seat made, in the turn that was asked for.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that no seat is asked twice.</para>
    /// <para>When to use: In a wait condition or an assertion.</para>
    /// <para>Expected outcome: The number of starts of that kind for that seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind: turn-talk, turn-orders, battle-talk or battle-orders.</param>
    /// <param name="seat">The seat's number.</param>
    public int Started(string kind, int seat) => Log.Count(entry => entry == $"+{kind} {seat}");

    /// <summary>Tells how many turn orders calls a seat made for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that no seat is asked twice for a turn.</para>
    /// <para>When to use: In a wait condition or an assertion.</para>
    /// <para>Expected outcome: The number of calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number.</param>
    /// <param name="turn">The turn.</param>
    public int AskedForTurn(int seat, int turn) => TurnCalls.Count(call => call.Seat == seat && call.Turn == turn);

    /// <summary>Holds a seat's turn orders calls until <see cref="Release"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one seat's plan back, so the gate stays closed.</para>
    /// <para>When to use: Before the session starts, or while the seat has no call open.</para>
    /// <para>Expected outcome: Each later turn orders call of the seat waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number.</param>
    public void Hold(int seat) => _gates[seat] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Lets a held seat answer, now and from then on.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the gate of a seat.</para>
    /// <para>When to use: After <see cref="Hold"/>.</para>
    /// <para>Expected outcome: The waiting call answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number.</param>
    public void Release(int seat)
    {
        if (_gates.TryGetValue(seat, out TaskCompletionSource? gate))
        {
            gate.TrySetResult();
        }
    }

    /// <summary>Tells which seat a request is for.</summary>
    /// <remarks>
    /// <para>Purpose: The request names the side that its commander leads.</para>
    /// <para>When to use: By the fake model.</para>
    /// <para>Expected outcome: The seat's number.</para>
    /// <para>Exceptions: Invalid operation when no side is named.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private int SeatOf(ChatRequest request)
    {
        string system = request.Messages[0]["content"]!.GetValue<string>();
        return (State ?? throw new InvalidOperationException("The state is not set.")).Seats
            .First(seat => system.Contains($"You command {seat.Home.DisplayName} in", StringComparison.Ordinal) || system.Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal)).Id.Number;
    }

    /// <summary>Tells the kind of a request.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of the turn from the calls of the battle, and talks from orders.</para>
    /// <para>When to use: By the fake model.</para>
    /// <para>Expected outcome: One of the four kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static string KindOf(ChatRequest request)
    {
        string last = request.Messages[^1]["content"]!.GetValue<string>();
        bool talk = last.Contains("# Diplomacy: turn", StringComparison.Ordinal);
        bool battle = talk
            ? last.Contains("battle beat", StringComparison.Ordinal)
            : request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);
        return (battle ? "battle-" : "turn-") + (talk ? "talk" : "orders");
    }

    /// <summary>Logs a call, holds it when its seat is held, and answers it.</summary>
    /// <remarks>
    /// <para>Purpose: The fake model's one handler.</para>
    /// <para>When to use: Called by the fake model.</para>
    /// <para>Expected outcome: A reply with no orders or no messages.</para>
    /// <para>Exceptions: Operation canceled when the session stops while the call waits.</para>
    /// </remarks>
    /// <param name="index">The call's number.</param>
    /// <param name="request">The request.</param>
    /// <param name="token">The cancellation token.</param>
    private async Task<ChatResult> AnswerAsync(int index, ChatRequest request, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(request);
        int seat = SeatOf(request);
        string kind = KindOf(request);
        (int Turn, int? Beat)? live = Live?.Invoke();
        lock (_lock)
        {
            Overlapped |= _open.GetValueOrDefault(seat) > 0;
            _open[seat] = _open.GetValueOrDefault(seat) + 1;
            _log.Add($"+{kind} {seat}");
            if (kind == "turn-orders")
            {
                _turnCalls.Add((seat, live?.Turn ?? 0, live?.Beat));
            }
        }

        try
        {
            if (kind == "turn-orders" && _gates.TryGetValue(seat, out TaskCompletionSource? gate))
            {
                await gate.Task.WaitAsync(token);
            }

            return FakeModelCalls.Text(Reply?.Invoke(seat, kind) ?? (kind.EndsWith("talk", StringComparison.Ordinal) ? Quiet : Orders));
        }
        finally
        {
            lock (_lock)
            {
                _open[seat]--;
                _log.Add($"-{kind} {seat}");
            }
        }
    }
}
