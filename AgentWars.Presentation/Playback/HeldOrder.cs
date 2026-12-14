using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Playback;

/// <summary>An order that stays drawn until movement ends.</summary>
/// <remarks>
/// <para>Purpose: A unit that arrives this turn would otherwise lose its line before it gets there.</para>
/// <para>When to use: Read from <see cref="HeldOrders"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="From">The hex it started the turn in, which is where its line starts.</param>
/// <param name="Destination">The hex the order named.</param>
/// <param name="Path">The hexes of a ferry's flight, or empty for a march, whose route the standing order holds.</param>
public sealed record HeldOrder(UnitId Unit, HexCell From, HexCell Destination, ImmutableArray<HexCell> Path);
