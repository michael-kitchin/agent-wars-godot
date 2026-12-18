using AgentWars.Core.Geometry;

namespace AgentWars.Godot.Terrain;

/// <summary>The area of one battle, for cutting what its map details read.</summary>
/// <remarks>
/// <para>Purpose: A battle's frame is azimuthal and small, so lines are cut to the runs near its center and city names to its own cells.</para>
/// <para>When to use: Set in <see cref="MapDetailSource.Battle"/> by <see cref="BattleLoader"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Center">The middle of the battle hex.</param>
/// <param name="RadiusKilometers">How far from the center the frame's corners lie, with a margin.</param>
/// <param name="Cells">The cells of the battle, margin included.</param>
internal sealed record BattleDetail(LatLng Center, double RadiusKilometers, IReadOnlySet<HexCell> Cells);
