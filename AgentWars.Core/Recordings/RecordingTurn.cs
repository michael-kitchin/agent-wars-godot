using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>One recorded turn, ready to show.</summary>
/// <remarks>
/// <para>Purpose: Holds the view of every side for the turn and the view of the turn before, from which an animation into this turn starts.</para>
/// <para>When to use: Returned by <see cref="MatchRecording.ReadTurn"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn number of the step.</param>
/// <param name="View">The view of every side that the step shows. A turn with a battle shows its first snapshot, except the last turn, which shows its newest.</param>
/// <param name="ViewBefore">The view of the turn before, as it ended, or null on the first step and when the turn before cannot be read.</param>
public sealed record RecordingTurn(int TurnNumber, MatchView View, MatchView? ViewBefore);
