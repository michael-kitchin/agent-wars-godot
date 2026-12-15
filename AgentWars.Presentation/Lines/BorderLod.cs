using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lines;

/// <summary>One level of detail of a border group, decoded.</summary>
/// <remarks>
/// <para>Purpose: The lines of one band of zoom.</para>
/// <para>When to use: Read from <see cref="BorderGroup"/>.</para>
/// <para>Expected outcome: Lines of two or more points.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MinZoom">The first zoom the level serves.</param>
/// <param name="MaxZoom">The zoom the level stops before, or null.</param>
/// <param name="CellDeg">The size of a cell in degrees.</param>
/// <param name="Lines">The decoded lines.</param>
public sealed record BorderLod(double MinZoom, double? MaxZoom, double CellDeg, ImmutableArray<ImmutableArray<LatLng>> Lines);
