using System.Collections.Immutable;
using System.Text.Json.Serialization;
using AgentWars.Core.Recordings;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Replay;

namespace AgentWars.Host.Protocol;

/// <summary>Answers a <see cref="ReplayStepRequest"/>.</summary>
/// <remarks>
/// <para>Purpose: Gives one recorded turn or beat, cut to what the client's seat may see.</para>
/// <para>When to use: Sent only to the client that asked.</para>
/// <para>Expected outcome: Carries the request number. With <see cref="Failed"/> or a <see cref="Refusal"/>, the view is null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number of the request that this answers.</param>
/// <param name="Step">The step that was asked for.</param>
/// <param name="View">The world map at the step, or null when the request failed or was refused.</param>
public sealed record ReplayStepUpdate(int Request, TimelineStep Step, MatchView? View) : HostMessage
{
    /// <summary>Gets the turn that the step shows or belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: The client's charts and toasts go by turn.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: The turn of <see cref="Step"/>. It is not sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [JsonIgnore]
    public int Turn => Step.Turn;

    /// <summary>Gets a value saying whether Play runs the turn before as it arrives here.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that has a battle before it is played once.</para>
    /// <para>When to use: By the client's playback.</para>
    /// <para>Expected outcome: True on the viewer's first step of a turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaysTurn { get; init; }

    /// <summary>Gets the battle facts of a beat, or null for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows a battle's map.</para>
    /// <para>When to use: By the client's playback.</para>
    /// <para>Expected outcome: Null on a turn's step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattlePart? Battle { get; init; }

    /// <summary>Gets the last beat of the battle that comes just before this step, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets Play show a battle's last beat.</para>
    /// <para>When to use: By the client's playback.</para>
    /// <para>Expected outcome: Set only after the last recorded beat of an ended battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndPart? BattleEnd { get; init; }

    /// <summary>Gets the last beat of this step's own battle, when this step is that beat and the battle has ended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that ended in the open turn, or that ended the match, has no later step that could show its last beat.</para>
    /// <para>When to use: By playback, and only on the last step of the timeline, because any other step leaves it to <see cref="BattleEnd"/> of the next.</para>
    /// <para>Expected outcome: Null for a turn, for any earlier beat and for a battle that was left or is still open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndPart? OwnBattleEnd { get; init; }

    /// <summary>Gets the view at the start of the turn before, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client play the turn that led here.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Null on the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchView? ViewBefore { get; init; }

    /// <summary>Gets the playback of the turn that led here, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The dice and moves.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: The seat's own playback, or the full one for a viewer of every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlayback? Playback { get; init; }

    /// <summary>Gets the sight lines of the turn that led here.</summary>
    /// <remarks>
    /// <para>Purpose: Shows an observer who saw whom.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Empty for a seated client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SightBeam> Sights { get; init; } = [];

    /// <summary>Gets where and when the shown units were formed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client label units.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: One birth for each unit shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];

    /// <summary>Gets every seat's report of the turn that led here.</summary>
    /// <remarks>
    /// <para>Purpose: A step of every side holds no report in its view, so the client's update comes from these.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Empty for a seated client, and when the answer would be too large with them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];

    /// <summary>Gets a value saying that the view shows every side.</summary>
    /// <remarks>
    /// <para>Purpose: The client draws it as an observer's view.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: True for an observer, false for a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsAllSides { get; init; }

    /// <summary>Gets a value saying that the host could not read the turn.</summary>
    /// <remarks>
    /// <para>Purpose: A failed read still answers, so the client never waits.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: False for an answer with a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed { get; init; }

    /// <summary>Gets the sentence for the player when the host refused the request.</summary>
    /// <remarks>
    /// <para>Purpose: Says why, with the request's number.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Null when the request was served.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; init; }
}
