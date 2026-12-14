using AgentWars.Core.Seats;

namespace AgentWars.Core.Memories;

/// <summary>A side whose units a commander's units do not fire at automatically.</summary>
/// <remarks>
/// <para>Purpose: Automatic fire skips a listed side, and the turn of the listing keeps a side that stays listed from being re-dated.</para>
/// <para>When to use: By the automatic fire rules, the reply handling and the match file.</para>
/// <para>Expected outcome: A side with the turn it was first listed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Side">The spared side.</param>
/// <param name="ListedTurn">The turn on which the side was first listed.</param>
public sealed record SparedSide(SeatId Side, int ListedTurn);
