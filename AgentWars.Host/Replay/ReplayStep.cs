using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Host.Replay;

/// <summary>Holds what a viewer may see of one step of a recorded match: a turn or a beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: The host's value for one replay step, built from the match file and ready to send or to show.</para>
/// <para>When to use: Made by <see cref="ReplaySteps"/>.</para>
/// <para>Expected outcome: The turn's view, the view before it, the playback that led to it, the sight lines and the births, all cut to the viewer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplayStep
{
    /// <summary>Gets the step of the timeline that this shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the step.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: A turn, or a beat of a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimelineStep Step { get; init; }

    /// <summary>Gets the turn this step shows or belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: The charts and the turn's update go by turn.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: A turn number of the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turn => Step.Turn;

    /// <summary>Gets a value saying whether Play runs the turn before as it arrives at this step.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that has a battle before it is played once, on the viewer's first step of it.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: True on the first step of a turn that has a turn before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaysTurn { get; init; }

    /// <summary>Gets the battle facts of a beat's step, or null for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows a battle's map.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Null on a turn's step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattlePart? Battle { get; init; }

    /// <summary>Gets the last beat of the battle that comes just before this step, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets Play show a battle's last beat before it leaves the battle's map.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Set only when the step before in the viewer's list is the last recorded beat of an ended battle.</para>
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

    /// <summary>Gets the view at the start of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The picture of the step.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Projected for the viewer's seat, or for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchView View { get; init; }

    /// <summary>Gets the view at the start of the turn before, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the panel play the turn that led here.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Null on the first turn, or when that frame is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchView? ViewBefore { get; init; }

    /// <summary>Gets the playback of the turn that led here, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The dice and moves of the resolution.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: The seat's own playback, or the full one for every side. Null when the file holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TurnPlayback? Playback { get; init; }

    /// <summary>Gets the sight lines of the turn that led here.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who saw whom, to a viewer of every side.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Empty for a seat's viewer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SightBeam> Sights { get; init; }

    /// <summary>Gets the places and turns where the shown units were formed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the panel label units.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: One birth for each unit the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitBirth> Births { get; init; }

    /// <summary>Gets every seat's report of the turn that led here.</summary>
    /// <remarks>
    /// <para>Purpose: A step of every side holds no report in its view, so the panel's update comes from these.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Empty for a seat's viewer, whose view holds the seat's own report, and for the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];
}
