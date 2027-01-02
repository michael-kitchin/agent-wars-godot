using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>What a beat step of a recording shows of its battle.</summary>
/// <remarks>
/// <para>Purpose: The board of the beat and what led to it.</para>
/// <para>When to use: In <see cref="RecordingStep.Battle"/>.</para>
/// <para>Expected outcome: Nothing before the board and no playback on a battle's first beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The board of the beat.</param>
/// <param name="ViewBefore">The board of the beat before, or null.</param>
/// <param name="Playback">What led from it to this one, or null.</param>
public sealed record RecordedBattlePart(BattleView View, BattleView? ViewBefore, BeatPlayback? Playback);

/// <summary>The end of a battle that was fought out, which the step after it shows.</summary>
/// <remarks>
/// <para>Purpose: The last beat's playback has no step of its own.</para>
/// <para>When to use: In <see cref="RecordingStep.BattleEnd"/>.</para>
/// <para>Expected outcome: The board after the last beat and what led to it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The board after the last beat.</param>
/// <param name="Playback">The playback of the last beat.</param>
/// <param name="EndReason">Why it ended, or null.</param>
public sealed record RecordedBattleEnd(BattleView View, BeatPlayback Playback, BattleEndReason? EndReason);

/// <summary>One step of a recording: a turn, or a beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Everything that a client needs to show the step.</para>
/// <para>When to use: From <see cref="MatchRecording.ReadStep"/>.</para>
/// <para>Expected outcome: The world map's part in <see cref="Turn"/>, which for a beat is the map of that beat, and the battle's parts beside it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step.</param>
/// <param name="Turn">The world map and the turn that led to it.</param>
public sealed record RecordingStep(TimelineStep Step, RecordingTurn Turn)
{
    /// <summary>Gets whether the turn before is played on the way into this step.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that begins with a battle plays before the battle, and not again after it.</para>
    /// <para>When to use: While the step is planned.</para>
    /// <para>Expected outcome: True for the first step of a turn that has a turn before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaysTurn { get; init; }

    /// <summary>Gets the battle's part of a beat step, or null for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The board to show.</para>
    /// <para>When to use: On a beat step.</para>
    /// <para>Expected outcome: The boards and the playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordedBattlePart? Battle { get; init; }

    /// <summary>Gets the end of a battle whose last beat was the step before this one.</summary>
    /// <remarks>
    /// <para>Purpose: Play shows the last beat before it moves on.</para>
    /// <para>When to use: While the step is planned.</para>
    /// <para>Expected outcome: Null for most steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordedBattleEnd? BattleEnd { get; init; }

    /// <summary>Gets the last beat of this step's own battle, when this step is that beat and the battle has ended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that ended in the open turn, or that ended the match, has no later step that could show its last beat.</para>
    /// <para>When to use: By playback, and only on the last step of the timeline, because any other step leaves it to <see cref="BattleEnd"/> of the next.</para>
    /// <para>Expected outcome: Null for a turn, for any earlier beat and for a battle that was left or is still open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordedBattleEnd? OwnBattleEnd { get; init; }
}
