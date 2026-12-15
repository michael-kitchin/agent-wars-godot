using AgentWars.Core.Campaigns;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Relations;

/// <summary>One AI side's posture at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Gives a chart the posture of each commander turn by turn, and whether its lead activity ran.</para>
/// <para>When to use: Recorded by <see cref="RelationsRecorder"/> for each AI side still in the match, after each turn resolves.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The commander's seat.</param>
/// <param name="TurnNumber">The turn that ended.</param>
/// <param name="Posture">The posture in force, or the default when none is stored.</param>
/// <param name="Declared">Whether the commander declared a posture.</param>
/// <param name="Acting">Whether the activity that the posture leads ran.</param>
public sealed record PostureEntry(SeatId Seat, int TurnNumber, Posture Posture, bool Declared, bool Acting);
