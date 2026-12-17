using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A human starts a tactical battle on a contested hex during planning.</summary>
/// <remarks>
/// <para>Purpose: The reference's entry button on a contested hex's marker. The battle runs at once, while the turn is still in planning.</para>
/// <para>When to use: By a seated human that is not Ready, while no battle runs and the match's battle option allows the fight.</para>
/// <para>Expected outcome: The battle starts, other humans wait and every AI seat plans again when it ends. A request that does not fit is refused with the reason and text of the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic hex that is fought over.</param>
public sealed record StartBattleRequest(HexCell Cell) : ClientMessage;
