using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A party edits a cargo slot of a carrier in the battle.</summary>
/// <remarks>
/// <para>Purpose: Boarding and debarking change the state at once, as they do in the reference, before the beat is committed.</para>
/// <para>When to use: By a human party, while the battle runs.</para>
/// <para>Expected outcome: The slot changes, or the request is rejected with the reference's text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell of the stack.</param>
/// <param name="Carrier">The carrier.</param>
/// <param name="Slot">The slot.</param>
/// <param name="Unit">The sub-unit to load, or null to unload.</param>
public sealed record BattleCargoSlotRequest(HexCell Cell, SubUnitId Carrier, int Slot, SubUnitId? Unit) : ClientMessage;
