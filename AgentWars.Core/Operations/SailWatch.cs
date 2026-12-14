namespace AgentWars.Core.Operations;

/// <summary>Where the ships of a sea operation stood, and since when.</summary>
/// <remarks>
/// <para>Purpose: A transit or a return that does not move is noticed by comparing this record with the ships' hexes.</para>
/// <para>When to use: By the sea operation advance, each planning turn.</para>
/// <para>Expected outcome: A record that names every remaining ship with its hex, and the planning turn on which those hexes were first seen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ShipHexKey">The key <c>&lt;id&gt;@&lt;hex&gt;</c> of each ship, sorted and joined with a comma. A ship with no known hex has an empty hex.</param>
/// <param name="SinceTurn">The planning turn on which the ships were first seen at those hexes.</param>
public sealed record SailWatch(string ShipHexKey, int SinceTurn);
