using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Board;

/// <summary>Enemy units that the viewer saw in a hex and cannot see now.</summary>
/// <remarks>
/// <para>Purpose: The map draws them as a muted marker at the last known hex.</para>
/// <para>When to use: Read from <see cref="MapBoard.LastSeen"/>.</para>
/// <para>Expected outcome: One entry per hex. A marker goes away when the hex is seen again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex where they were seen.</param>
/// <param name="Units">What the viewer last saw there.</param>
public sealed record LastSeenGroup(HexCell Cell, ImmutableArray<UnitIntel> Units, double Opacity = 0.5);
