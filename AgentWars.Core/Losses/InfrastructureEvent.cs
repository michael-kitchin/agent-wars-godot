using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Losses;

/// <summary>A city, airport or seaport that was destroyed.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's infrastructure destroyed events, which commanders can subscribe to.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic hex.</param>
/// <param name="Type">What was hit: urban, airport or seaport.</param>
/// <param name="Rubble">The count of cells turned to rubble.</param>
/// <param name="AirUnits">The count of air units destroyed with an airport.</param>
public sealed record InfrastructureEvent(HexCell Cell, StrikeTarget Type, int Rubble, int AirUnits);
