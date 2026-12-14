using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>Measures the hops between two hexes for the campaign rules.</summary>
/// <remarks>
/// <para>Purpose: Lets the rules take their distances from a function, so a test can pass its own.</para>
/// <para>When to use: Pass <see cref="HexRange.Distance"/> in the match.</para>
/// <para>Expected outcome: The hops, or null when the hexes are too far apart to measure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="from">The first hex.</param>
/// <param name="to">The second hex.</param>
public delegate int? HopDistance(HexCell from, HexCell to);
