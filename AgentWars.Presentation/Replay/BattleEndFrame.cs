using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Replay;

/// <summary>The last beat of a battle that ended just before a step.</summary>
/// <remarks>
/// <para>Purpose: A battle's last beat has no recorded picture after it, so Play shows it on the way to the next step.</para>
/// <para>When to use: On the <see cref="ReplayFrame"/> that follows a battle's last recorded beat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The battle before its last beat resolved.</param>
/// <param name="Playback">What the last beat did.</param>
/// <param name="EndReason">Why the battle ended, or null when none was recorded.</param>
public sealed record BattleEndFrame(BattleView View, BeatPlayback Playback, BattleEndReason? EndReason);
