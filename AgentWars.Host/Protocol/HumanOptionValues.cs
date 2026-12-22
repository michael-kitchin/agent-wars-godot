using AgentWars.Core.State;

namespace AgentWars.Host.Protocol;

/// <summary>The options for several humans that a client asks the host to change.</summary>
/// <remarks>
/// <para>Purpose: Keeps the three values together, so that a request that changes only messages and agreements carries none of them.</para>
/// <para>When to use: Pass it to <c>SeatClient.ChangeOptionsAsync</c> from the Match tab of Settings.</para>
/// <para>Expected outcome: The request holds exactly these values, and the host checks each of them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnTimer">The turn timer as the request writes it: "off", or the minutes as digits.</param>
/// <param name="PlayerDrops">What a dropped player's side does.</param>
/// <param name="PauseOnDisconnect">When the match pauses for lack of a human.</param>
public sealed record HumanOptionValues(string TurnTimer, PlayerDrops PlayerDrops, PauseOnDisconnect PauseOnDisconnect);
