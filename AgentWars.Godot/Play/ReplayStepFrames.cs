using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Host.Replay;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>Turns a step that the host cut for this client into the frame that the replay player shows.</summary>
/// <remarks>
/// <para>Purpose: A step that came over the connection and a step that was read from the file in this process share one way into a frame, so a viewer sees the same picture either way.</para>
/// <para>When to use: On a worker, when a replay source has the step. It builds boards, which is slow for a large map.</para>
/// <para>Expected outcome: A frame whose boards use the viewer's seat, or every side with no fog.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplayStepFrames
{
    /// <summary>Makes the frame of a step.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hired units from the births, so the Forces readout leaves other sides' mercenaries out, and passes the viewer to the builder.</para>
    /// <para>When to use: When a step has arrived.</para>
    /// <para>Expected outcome: The frame, with a script when the step has a view before and a playback.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or step.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="step">The step.</param>
    /// <param name="viewer">The seat that the board is for, or null when none is known.</param>
    /// <param name="allSides">Whether the step shows every side with no fog.</param>
    public static ReplayFrame Build(GameMap map, ReplayStep step, SeatId? viewer, bool allSides)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(step);
        ImmutableHashSet<UnitId> hired = step.Births.IsDefaultOrEmpty ? [] : [.. step.Births.Where(birth => birth.IsMercenary).Select(birth => birth.Unit)];
        return ReplayFrameBuilder.Build(new ReplayFrameInput
        {
            Map = map,
            Step = step.Step,
            PlaysTurn = step.PlaysTurn,
            Battle = step.Battle is { } battle ? new BattleFrame(battle.View, battle.ViewBefore, battle.Playback) : null,
            BattleEnd = EndOf(step.BattleEnd),
            OwnBattleEnd = EndOf(step.OwnBattleEnd),
            View = step.View,
            ViewBefore = step.ViewBefore,
            Playback = step.Playback,
            Sights = step.Sights.IsDefault ? [] : step.Sights,
            Mercenaries = hired,
            Reports = step.Reports.IsDefault ? [] : step.Reports,
            Births = step.Births.IsDefault ? [] : step.Births,
            Viewer = allSides ? null : viewer,
            Observing = allSides,
        });
    }

    /// <summary>Hands on the host's battle end, or null.</summary>
    /// <param name="end">The host's part.</param>
    private static BattleEndFrame? EndOf(BattleEndPart? end) => end is null ? null : new BattleEndFrame(end.View, end.Playback, end.EndReason);
}
