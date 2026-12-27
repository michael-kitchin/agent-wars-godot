using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>What the build buttons need of the map.</summary>
/// <remarks>
/// <para>Purpose: The buttons stand over panels in the world, so they ask the map where the panels are and what is in front of them.</para>
/// <para>When to use: Made once by the match after its map is built.</para>
/// <para>Expected outcome: An immutable set of the map's parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Panels">The panels on the map.</param>
/// <param name="Rig">The map's camera.</param>
/// <param name="GroundOf">Where a hex's ground is on the screen, or null behind the camera.</param>
/// <param name="PieceDistance">How far along a ray the nearest unit piece is, or null.</param>
/// <param name="GroundDistance">How far along a ray the ground is, or null.</param>
internal sealed record BuildStage(BuildPanelLayer Panels, CameraRig Rig, Func<HexCell, Vector2?> GroundOf, Func<GroundRayStart, double?> PieceDistance, Func<GroundRayStart, double?> GroundDistance);
