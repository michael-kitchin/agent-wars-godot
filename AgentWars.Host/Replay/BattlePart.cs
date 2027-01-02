using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Replay;

/// <summary>The battle facts of a beat's step, cut to the viewer.</summary>
/// <remarks>
/// <para>Purpose: A beat shows a battle's map. This carries its board, and what led to it.</para>
/// <para>When to use: Built by <see cref="ReplaySteps"/> and sent as it is.</para>
/// <para>Expected outcome: The board of the beat, the board of the beat before when the viewer saw it too, and the playback that led here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The battle at the beat.</param>
/// <param name="ViewBefore">The battle at the beat before, or null.</param>
/// <param name="Playback">The dice and moves that led here, or null.</param>
public sealed record BattlePart(BattleView View, BattleView? ViewBefore, BeatPlayback? Playback);

/// <summary>The playback of a battle's last beat, which has no frame after it.</summary>
/// <remarks>
/// <para>Purpose: Play shows the last dice and movement of a battle before the world map returns.</para>
/// <para>When to use: On the step that follows the last beat of an ended battle in the viewer's timeline.</para>
/// <para>Expected outcome: The board of the last beat and its playback. The client works out the board after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The battle at its last beat.</param>
/// <param name="Playback">The dice and moves of that beat.</param>
/// <param name="EndReason">Why the battle ended, or null when a party left it.</param>
public sealed record BattleEndPart(BattleView View, BeatPlayback Playback, BattleEndReason? EndReason);
