using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>One hex of a regional map.</summary>
/// <remarks>
/// <para>Purpose: Carries one row of a regional manifest.</para>
/// <para>When to use: Read it from a <see cref="RegionManifest"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic cell.</param>
/// <param name="Role">How the hex belongs to the map.</param>
/// <param name="SideGroupId">The home region of member land, or null.</param>
public sealed record RegionHex(HexCell Cell, HexRole Role, string? SideGroupId);
