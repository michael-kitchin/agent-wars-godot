using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Replay;

/// <summary>One step of a playback, ready to draw.</summary>
/// <remarks>
/// <para>Purpose: Holds what the client needs for a step: the view for the top bar and the chips, the board for the map, the board that the animation starts from, the animation itself and its sight lines. All of it is made on a worker, so the main thread only shows it.</para>
/// <para>When to use: Returned by <see cref="ReplayFrames.Read"/>.</para>
/// <para>Expected outcome: An immutable value. The script is null when nothing moves, and the start board is null on the first step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The turn or battle beat that the frame shows.</param>
/// <param name="View">The world map at the step, as the viewer sees it.</param>
/// <param name="Board">The world map's board to show once the step is on screen.</param>
/// <param name="StartBoard">The board that the animation starts from, which is the newest snapshot of the turn before. Null on the first step.</param>
/// <param name="Script">The animation of the turn before, which leads into this one, or null when it has nothing to show.</param>
/// <param name="Sights">The sight lines of the turn's first stage.</param>
public sealed record ReplayFrame(TimelineStep Step, MatchView View, MapBoard Board, MapBoard? StartBoard, PlaybackScript? Script, SightLines Sights)
{
    /// <summary>Gets the turn that the step shows or belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: The charts and the reports go by turn.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: The turn of the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnNumber => Step.Turn;

    /// <summary>Gets a value saying whether Play runs the turn before as it arrives here.</summary>
    /// <remarks>
    /// <para>Purpose: A turn with a battle before it is played once.</para>
    /// <para>When to use: By <see cref="StepPlans"/>.</para>
    /// <para>Expected outcome: True on the viewer's first step of a turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaysTurn { get; init; }

    /// <summary>Gets the battle facts of a beat, or null for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows a battle's map.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: Null on a turn's step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFrame? Battle { get; init; }

    /// <summary>Gets the last beat of the battle that ended just before this step, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets Play show it.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: Set only after the last recorded beat of an ended battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndFrame? BattleEnd { get; init; }

    /// <summary>Gets the last beat of this step's own battle, when this step is that beat and the battle has ended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that ended in the open turn, or that ended the match, has no later step that could show its last beat.</para>
    /// <para>When to use: By playback, and only on the last step of the timeline, because any other step leaves it to <see cref="BattleEnd"/> of the next.</para>
    /// <para>Expected outcome: Null for a turn, for any earlier beat and for a battle that was left or is still open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndFrame? OwnBattleEnd { get; init; }

    /// <summary>The hired units of every side.</summary>
    /// <remarks>
    /// <para>Purpose: The top bar's Forces count leaves them out, as the Electron game does.</para>
    /// <para>When to use: When the top bar shows <see cref="View"/>.</para>
    /// <para>Expected outcome: The IDs of the mercenaries of this turn and the turn before. The boards already mark them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<UnitId> Mercenaries { get; init; } = [];

    /// <summary>Every seat's report of the turn that led here, for a step of every side of the running match.</summary>
    /// <remarks>
    /// <para>Purpose: The step's update is summed up from them.</para>
    /// <para>When to use: When the step's update is shown.</para>
    /// <para>Expected outcome: Empty for a player's step and for a recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];

    /// <summary>Where and when the shown units were formed.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that was lost before this client loaded the match still shows its flag.</para>
    /// <para>When to use: Before the step's update is shown.</para>
    /// <para>Expected outcome: Empty for a recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];
}
