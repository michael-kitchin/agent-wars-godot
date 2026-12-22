using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Replay;

/// <summary>Holds what a viewer may see of one recorded beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: The host's value for one beat replay step, built from the match file and ready to send or to show.</para>
/// <para>When to use: Made by <see cref="ReplaySteps.BuildBeat"/>.</para>
/// <para>Expected outcome: The battle's view at the beat, the view of the beat before it, and the playback that led to the beat, all cut to the viewer by the battle's own sight rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplayBeat
{
    /// <summary>Gets the beat this step shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the step.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: A beat number of the battle, counted from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Beat { get; init; }

    /// <summary>Gets the battle as it stood at the start of the beat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The picture of the step.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Null when the viewer did not see the battle at that beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleView? View { get; init; }

    /// <summary>Gets the battle as it stood at the start of the beat before, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the panel play the beat that led here.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: Null on the first beat, when the beat before left no frame, or when the viewer did not see it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleView? ViewBefore { get; init; }

    /// <summary>Gets the playback of the beat that led here, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The dice and moves of the beat.</para>
    /// <para>When to use: By the replay panel.</para>
    /// <para>Expected outcome: The whole playback for a party and for every side, the cut of a watcher's fog, or null when the file holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BeatPlayback? Playback { get; init; }
}
