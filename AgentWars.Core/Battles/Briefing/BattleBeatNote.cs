using AgentWars.Core.Losses;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>What a commander wrote and lost in one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: A beat's note of a battle, as the reference stores it in its turn notes with the scope <c>tactical</c>: the strategy text and the beat's losses of each side.</para>
/// <para>When to use: Pass the notes of the battle that came before the beat being briefed.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beat">The beat number the note is for.</param>
/// <param name="StrategyText">The strategy the commander wrote for the beat, or null.</param>
/// <param name="OwnLosses">The commander's own losses of the beat.</param>
/// <param name="OtherLosses">The losses of every other side in the beat.</param>
public sealed record BattleBeatNote(int Beat, string? StrategyText, PlayerLossSummary OwnLosses, PlayerLossSummary OtherLosses);
