using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Fog;

/// <summary>What a seat knows of a unit of another owner.</summary>
/// <remarks>
/// <para>Purpose: Holds where the unit was last seen and for how long the sighting counts.</para>
/// <para>When to use: In a seat's intel, one for each unit that it has seen.</para>
/// <para>Expected outcome: An immutable value. A sighting that is not current is stale.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that was seen.</param>
/// <param name="Owner">The unit's owner when it was seen, which can be Neutral.</param>
/// <param name="Cell">The hex where it was seen.</param>
/// <param name="IsCurrent">Whether the sighting is from this turn.</param>
/// <param name="LastSeenTurn">The turn of the sighting.</param>
/// <param name="StaleUntilTurn">The last turn on which the sighting is kept.</param>
public readonly record struct UnitIntel(UnitId Unit, Owner Owner, HexCell Cell, bool IsCurrent, int LastSeenTurn, int StaleUntilTurn);
