using AgentWars.Core.Units;

namespace AgentWars.Presentation.Lobby;

/// <summary>One unit type in the Forces section.</summary>
/// <remarks>
/// <para>Purpose: The cap a side may field and the price of the unit on the chosen map.</para>
/// <para>When to use: In <see cref="ForcesSection.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Cap">The most units of the type a side may field at the chosen size.</param>
/// <param name="Price">The price in production, or null when the map's rules were not read.</param>
public sealed record ForcesRow(UnitType Type, int Cap, int? Price);
