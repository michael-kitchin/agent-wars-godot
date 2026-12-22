using AgentWars.Core.Consultations;
using AgentWars.Core.State;

namespace AgentWars.Host.Tests.Support;

/// <summary>What a test changes about a session that a model plays in.</summary>
/// <remarks>
/// <para>Purpose: Keeps the constructor of <see cref="ModelSessionHarness"/> short.</para>
/// <para>When to use: Pass it when a test needs something other than the defaults.</para>
/// <para>Expected outcome: An immutable value whose defaults give a match of three turns with no talks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record ModelSessionSetup
{
    /// <summary>The number of turns after which the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a match short.</para>
    /// <para>When to use: In a test that plays on after the third turn, or ends sooner.</para>
    /// <para>Expected outcome: 3 unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnLimit { get; init; } = 3;

    /// <summary>Whether the session starts from a stored state, as a load does.</summary>
    public bool IsLoaded { get; init; }

    /// <summary>Changes the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test start from a prepared match.</para>
    /// <para>When to use: For a seat that is out, or for options that differ.</para>
    /// <para>Expected outcome: Null keeps the opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<MatchState, MatchState>? Prepare { get; init; }

    /// <summary>When the model seats are consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between a consultation on events and one each turn.</para>
    /// <para>When to use: In a test about the policy.</para>
    /// <para>Expected outcome: Every turn unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultMode Mode { get; init; } = ConsultMode.EveryTurn;

    /// <summary>Whether the model seats make a talk call before their orders call.</summary>
    /// <remarks>
    /// <para>Purpose: A test that counts or orders the calls sees only the orders calls.</para>
    /// <para>When to use: In a test about talks.</para>
    /// <para>Expected outcome: Off unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Messages { get; init; }

    /// <summary>The clock of the round of talks.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test pass the limit of a round without waiting.</para>
    /// <para>When to use: In a test about that limit.</para>
    /// <para>Expected outcome: Null uses the system clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeProvider? Time { get; init; }

    /// <summary>The number of the seat whose holder may change the options.</summary>
    /// <remarks>
    /// <para>Purpose: Names the host seat.</para>
    /// <para>When to use: In a test about the options.</para>
    /// <para>Expected outcome: Null lets nobody change them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? HostSeat { get; init; }

    /// <summary>How clients reach the host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test use real sockets.</para>
    /// <para>When to use: In a test about the connection.</para>
    /// <para>Expected outcome: Null connects in this process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ITestTopology? Topology { get; init; }

    /// <summary>The numbers of the AI seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Mixes seats led by a model and scripted ones.</para>
    /// <para>When to use: In a test with both kinds.</para>
    /// <para>Expected outcome: Null leads every AI seat. The others are scripted. A human seat that is named here has a model ready for when it is handed over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<int>? LedSeats { get; init; }

    /// <summary>The queue that the commanders report to, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A test of the status and the activity log reads it.</para>
    /// <para>When to use: Set it in such a test.</para>
    /// <para>Expected outcome: Null means that nothing is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Host.Commanders.CommanderNews? News { get; init; }

    /// <summary>Whether the models plan when the session starts.</summary>
    /// <remarks>
    /// <para>Purpose: A test of Start begins with planning off.</para>
    /// <para>When to use: Leave it out, except in such a test.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn { get; init; } = true;

    /// <summary>The full-detail choice, or null for a match that keeps none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test play a match whose file holds every prompt, reply and draw.</para>
    /// <para>When to use: In tests of full detail.</para>
    /// <para>Expected outcome: Null by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal AgentWars.Host.Recording.FullDetail? Detail { get; init; }

    /// <summary>The made-up key that the seats' models use, or null for the default one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test choose a key whose JSON form differs from its plain form.</para>
    /// <para>When to use: In tests of redaction.</para>
    /// <para>Expected outcome: A made-up text. Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Key { get; init; }

    /// <summary>Whether an all-AI session waits for an observer, or null to follow the seats.</summary>
    /// <remarks>
    /// <para>Purpose: A battle between model-led seats runs on its own only when no observer is awaited.</para>
    /// <para>When to use: Set to false in a battle test.</para>
    /// <para>Expected outcome: Null follows the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? WaitsForObserver { get; init; }

    /// <summary>Gets the setups that the roster knows for the led seats.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test have the roster name each seat's model, as a real run does.</para>
    /// <para>When to use: By tests of what the keeper writes of the commanders.</para>
    /// <para>Expected outcome: Null for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<AgentWars.Core.Seats.SeatId, AgentWars.Host.Commanders.CommanderSetup>? Setups { get; init; }

    /// <summary>How the stand-in commander is set up, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test answer "stand-in" for a player who dropped.</para>
    /// <para>When to use: Set by the tests of the stand-in commander.</para>
    /// <para>Expected outcome: Null by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Host.Sessions.StandIns.StandInSetup? StandIn { get; init; }

    /// <summary>The built-in commander of the session, or null for the scripted one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test count which seats the built-in commander was asked for.</para>
    /// <para>When to use: In a test that hands a seat to the AI.</para>
    /// <para>Expected outcome: Null uses the scripted commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Core.Commanders.ICommander? Commander { get; init; }
}
