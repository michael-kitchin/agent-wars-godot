using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>An answer to an offer of a tactical battle.</summary>
/// <remarks>
/// <para>Purpose: Lets the offered human, or for an offer between AI seats a local observer, fight an offered hex or ignore the offer.</para>
/// <para>When to use: While the host holds a turn for its battle offers.</para>
/// <para>Expected outcome: The hex goes to the battles of the turn, or the offer is ignored and the strategic dice settle it. A request that does not fit is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the offer was made for.</param>
/// <param name="Fight">The hex to fight, or null to ignore the offer.</param>
public sealed record BattleChoiceRequest(int TurnNumber, HexCell? Fight) : ClientMessage;
