using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Replay;

/// <summary>One beat of a battle that a beat source hands to the player.</summary>
/// <remarks>
/// <para>Purpose: Holds what the beat replay draws: the battle at the beat, the battle before it, and the playback that led to it.</para>
/// <para>When to use: Made by a beat source from the host's answer.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beat">The beat number, counted from 1.</param>
/// <param name="View">The battle at the start of the beat.</param>
/// <param name="Before">The battle at the start of the beat before, or null.</param>
/// <param name="Playback">The playback of the beat that led here, or null.</param>
public sealed record BeatFrame(int Beat, BattleView View, BattleView? Before, BeatPlayback? Playback);
