using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Host.Replay;

/// <summary>Holds what a viewer may see of one recorded turn.</summary>
/// <remarks>
/// <para>Purpose: The host's value for one replay step, built from the match file and ready to send or to show.</para>
/// <para>When to use: Made by <see cref="ReplaySteps.Build"/>.</para>
/// <para>Expected outcome: The turn's view, the view before it, the playback that led to it, the sight lines and the births, all cut to the viewer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplayStep
{
    /// <summary>Gets the turn this step shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the step.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: A turn number of the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Turn { get; init; }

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
