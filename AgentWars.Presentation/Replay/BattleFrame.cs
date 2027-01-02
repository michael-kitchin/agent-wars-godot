using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Replay;

/// <summary>The battle facts of one step that is a beat.</summary>
/// <remarks>
/// <para>Purpose: A beat shows a battle's own map, and its animation needs the beat before.</para>
/// <para>When to use: On a <see cref="ReplayFrame"/> of a beat.</para>
/// <para>Expected outcome: An immutable value. The two later parts are null when the beat before is not recorded or not visible.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The battle as the viewer sees it at the beat.</param>
/// <param name="Before">The battle at the beat before, or null.</param>
/// <param name="Playback">What happened between the two, or null.</param>
public sealed record BattleFrame(BattleView View, BattleView? Before, BeatPlayback? Playback);
