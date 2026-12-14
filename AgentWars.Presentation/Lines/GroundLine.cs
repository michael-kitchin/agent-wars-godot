using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Lines;

/// <summary>One line over the ground: a border, a road or a railway.</summary>
/// <remarks>
/// <para>Purpose: The packs give lines as latitudes and longitudes. This holds one with its kind, until the map's frame turns it into world places.</para>
/// <para>When to use: Read from <see cref="GroundLineData"/>, and cut into tiles by <see cref="LineTiles"/>.</para>
/// <para>Expected outcome: Two or more points, in degrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind of line.</param>
/// <param name="Points">The points in order.</param>
public sealed record GroundLine(GroundLineKind Kind, ImmutableArray<LatLng> Points);
