using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws a route as flat ribbons that follow the ground.</summary>
/// <remarks>
/// <para>Purpose: Each part of the route, from <see cref="RouteLine"/>, is a flat ribbon that is a child of its terrain column, with an arrowhead in the last column, so that the route moves with the ground under it. The whole route is never moved as one piece: a route a quarter of the world long would jump while one of its ends is in view.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/>, and again after the relief changes, because the ribbons follow the drawn heights.</para>
/// <para>Expected outcome: A ribbon about 0.8 units wide lifted 0.4 units above the ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RouteLayer : Node
{
    /// <summary>The half width of a ribbon.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the ribbon's width.</para>
    /// <para>When to use: By <see cref="RibbonMesh"/>.</para>
    /// <para>Expected outcome: 0.4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double HalfWidth = 0.4;

    /// <summary>The nodes made by the last build.</summary>
    /// <remarks>
    /// <para>Purpose: Freed when the route is built again.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Empty before the first build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<MeshInstance3D> _nodes = [];

    /// <summary>The material of the ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: Unshaded and visible from both sides.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A teal color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly StandardMaterial3D _material = new()
    {
        AlbedoColor = new Color(0.08f, 0.72f, 0.65f),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>Builds or rebuilds the ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the old ribbons and makes one for each part.</para>
    /// <para>When to use: After the terrain is built and after the relief changes.</para>
    /// <para>Expected outcome: Ribbons under the columns, and an arrowhead after the last part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="parts">The route's parts for the current ground.</param>
    public void Build(TerrainView terrain, ImmutableArray<RoutePart> parts)
    {
        foreach (MeshInstance3D node in _nodes)
        {
            node.QueueFree();
        }

        _nodes.Clear();
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            ArrayMesh band = RibbonMeshes.Ribbon(part.Points, HalfWidth);
            var ribbon = new MeshInstance3D { Name = $"Route{index}", Mesh = band, MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            GC.KeepAlive(band);
            ribbon.CustomAabb = RibbonMeshes.Box(part.Points);
            terrain.ColumnAt(part.Column).AddChild(ribbon);
            _nodes.Add(ribbon);
            if (index == parts.Length - 1)
            {
                ArrayMesh head = RibbonMeshes.Arrow(part.Points, 1.6, 0.9);
                var arrow = new MeshInstance3D { Name = "RouteArrow", Mesh = head, MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                GC.KeepAlive(head);
                arrow.CustomAabb = RibbonMeshes.Box(part.Points);
                terrain.ColumnAt(part.Column).AddChild(arrow);
                _nodes.Add(arrow);
            }
        }
    }
}
