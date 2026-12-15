using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Commanders;

/// <summary>What a client calls to start and stop the commanders and to change one.</summary>
/// <remarks>
/// <para>Purpose: A client's own thread must never touch the match. Each call posts a command to the session loop, which applies it between two other events.</para>
/// <para>When to use: From the client's thread, through the local match.</para>
/// <para>Expected outcome: Each call returns at once. A command that finds the queue closed or full is dropped, so a match that has ended never throws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderControls
{
    /// <summary>The session's queue, where each command is posted for the loop.</summary>
    private readonly SessionQueue _queue;

    /// <summary>The roster whose planning state and model flag the client reads.</summary>
    private readonly CommanderRoster _roster;

    /// <summary>Makes the controls of one session.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the client's calls to the session's queue and roster without giving the client either.</para>
    /// <para>When to use: Once, by the host session when it is made.</para>
    /// <para>Expected outcome: Controls that post to the queue and read the roster's flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queue">The session's queue.</param>
    /// <param name="roster">The session's commander roster.</param>
    internal CommanderControls(SessionQueue queue, CommanderRoster roster)
    {
        _queue = queue;
        _roster = roster;
    }

    /// <summary>Whether the models plan now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client show Start or Stop.</para>
    /// <para>When to use: From the client's thread, as often as it likes.</para>
    /// <para>Expected outcome: The state after the last command that the loop has applied. Planning turns itself off when no active AI side has a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn => _roster.PlanningOn;

    /// <summary>Whether some AI side has, or will have, a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's automatic next turn waits while planning is off and a side has a model, so the turns do not run through on standing orders alone.</para>
    /// <para>When to use: From the client's thread.</para>
    /// <para>Expected outcome: True when some seat is set up to plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnySideHasModel => _roster.AnyModel;

    /// <summary>Lets the models plan again.</summary>
    /// <remarks>
    /// <para>Purpose: Start. The seats that Stop gave standing orders in this turn plan again.</para>
    /// <para>When to use: When the player starts the commanders.</para>
    /// <para>Expected outcome: Ignored when no active AI side has a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start() => _queue.TryPostNow(new PlanningStarted());

    /// <summary>Stops every model consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Stop. The seats that models lead play their standing orders.</para>
    /// <para>When to use: When the player stops the commanders.</para>
    /// <para>Expected outcome: The turn can resolve without the models.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop() => _queue.TryPostNow(new PlanningStopped());

    /// <summary>Stops one seat's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel one commander, and leave the others planning.</para>
    /// <para>When to use: When the player cancels one side's planning.</para>
    /// <para>Expected outcome: The seat plays its standing orders this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    public void Cancel(SeatId seat) => _queue.TryPostNow(new CommanderCancelRequested(seat));

    /// <summary>Changes a seat's model, key, reasoning effort or provider.</summary>
    /// <remarks>
    /// <para>Purpose: A changed setup ends the seat's consultation and starts it again, when planning is on. A seat whose model or key is taken away goes to the built-in commander.</para>
    /// <para>When to use: When the player edits a commander during a match.</para>
    /// <para>Expected outcome: Counts at once while the seat still plans or holds only standing orders, and from the next turn once its own plan is committed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="setup">The new setup.</param>
    public void Change(SeatId seat, CommanderSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        _queue.TryPostNow(new CommanderChanged(seat, setup));
    }

    /// <summary>Sets the tool groups and the consultation rule for every model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: The Commanders tab's cells. A running consultation goes on with the groups it began with.</para>
    /// <para>When to use: When the player presses a cell of the tab.</para>
    /// <para>Expected outcome: Each model-led seat uses the groups from its next consultation. Events decides when a seat is consulted.</para>
    /// <para>Exceptions: An argument null exception when the groups are default.</para>
    /// </remarks>
    /// <param name="groups">The ids of the groups that are on.</param>
    /// <param name="events">True to consult when something happened, false to consult every turn.</param>
    public void ChangeTools(System.Collections.Immutable.ImmutableArray<string> groups, bool events)
    {
        if (groups.IsDefault)
        {
            throw new ArgumentNullException(nameof(groups));
        }

        _queue.TryPostNow(new ToolsChanged(groups, events));
    }

    /// <summary>Changes a seat's doctrine or nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Neither ends a consultation. A doctrine takes effect from the next one.</para>
    /// <para>When to use: When the player edits a commander during a match.</para>
    /// <para>Expected outcome: The match state has the doctrine and the cleaned nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="doctrine">The doctrine, or null to keep it.</param>
    /// <param name="nickname">The nickname as typed.</param>
    public void Describe(SeatId seat, SeatDoctrine? doctrine, string? nickname) => _queue.TryPostNow(new CommanderDescribed(seat, doctrine, nickname));
}
