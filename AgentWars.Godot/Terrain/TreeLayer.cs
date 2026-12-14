using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Where trees may stand.</summary>
/// <param name="Cells">The forest cells that get trees.</param>
/// <param name="KeepFree">The cells whose center keeps no tree, because a coin may stand there.</param>
internal sealed record ForestGround(ImmutableArray<HexCell> Cells, ImmutableArray<HexCell> KeepFree);

/// <summary>Draws trees on the forest hexes.</summary>
/// <remarks>
/// <para>Purpose: One <c>MultiMesh</c> for each terrain chunk that has trees, as a child of its column, with a cone of 5 sides about 0.5 units high. Trees do not cast shadows. They stand on the drawn ground, so they move when the relief changes. A <c>MultiMeshInstance3D</c> also needs a custom box, because the engine cannot see that the ground raises its instances.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: About 40 trees in each forest hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TreeLayer : IGroundLayer
{
    /// <summary>The height of a tree in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the cone's size.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float TreeHeight = 0.5f;

    /// <summary>The terrain that the trees stand on, or null before <see cref="Build"/>.</summary>
    private TerrainView? _terrain;

    /// <summary>The map's forest cells and the cells whose center keeps no tree.</summary>
    private ForestGround _forest = new([], []);

    /// <summary>The cells whose trees are left out now.</summary>
    private HashSet<HexCell> _hidden = [];

    /// <summary>The groups of trees, one for each terrain chunk that has some, whose heights <see cref="Refresh"/> sets again.</summary>
    private readonly List<(MultiMeshInstance3D Node, ImmutableArray<WorldPoint> Trees)> _groups = [];

    /// <summary>Places the trees and adds the multimeshes to their columns.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="TreePlacement"/> to every forest hex, then groups the trees by column and chunk row.</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: Multimesh nodes under the terrain columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="forest">The forest cells, and the cells whose center keeps no tree.</param>
    /// <param name="hidden">The cells whose trees are left out from the start, because the seat has not explored them.</param>
    public void Build(TerrainView terrain, ForestGround forest, HashSet<HexCell> hidden)
    {
        _terrain = terrain;
        _forest = forest;
        Populate(hidden);
    }

    /// <summary>Plants the trees again without those of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Trees tell the terrain class, so a hex that the seat has not explored has none.</para>
    /// <para>When to use: When a view arrives, with the unexplored hexes. It does nothing when the set is the one already drawn.</para>
    /// <para>Expected outcome: Only the trees of the other hexes stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hidden">The hexes whose trees are left out.</param>
    public void Hide(HashSet<HexCell> hidden)
    {
        if (_terrain is null || hidden.SetEquals(_hidden))
        {
            return;
        }

        foreach ((MultiMeshInstance3D node, _) in _groups)
        {
            node.GetParent()?.RemoveChild(node);
            node.QueueFree();
        }

        _groups.Clear();
        Populate(hidden);
    }

    /// <summary>Makes the multimeshes of the forest cells that are not hidden.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that plants trees, for <see cref="Build"/> and <see cref="Hide"/>.</para>
    /// <para>When to use: After the groups of the last planting are freed.</para>
    /// <para>Expected outcome: One node for each chunk with trees, standing on the drawn ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hidden">The cells whose trees are left out.</param>
    private void Populate(HashSet<HexCell> hidden)
    {
        _hidden = hidden;
        TerrainView terrain = _terrain!;
        MapSurface surface = terrain.Ground!.Surface;
        SurfaceFrame frame = surface.Frame;
        HashSet<HexCell> coinCells = [.. _forest.KeepFree];
        Dictionary<(int Column, int Row), List<WorldPoint>> groups = [];
        foreach (HexCell cell in _forest.Cells.Where(cell => !hidden.Contains(cell)))
        {
            WorldPoint? coin = coinCells.Contains(cell) ? frame.WorldAt(HexGrid.Center(cell)) : null;
            foreach (WorldPoint tree in TreePlacement.Place(surface, cell, coin))
            {
                int row = Math.Clamp((int)Math.Floor(((tree.Z / frame.WorldDepth) + 0.5) * TerrainColumns.Count), 0, TerrainColumns.Count - 1);
                (int, int) key = (TerrainColumns.IndexOf(frame, tree.X), row);
                if (!groups.TryGetValue(key, out List<WorldPoint>? list))
                {
                    list = [];
                    groups[key] = list;
                }

                list.Add(tree);
            }
        }

        var cone = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.25f, Height = TreeHeight, RadialSegments = 5, Rings = 1 };
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.32f, 0.18f), Roughness = 1f };
        foreach (((int column, int row), List<WorldPoint> trees) in groups.OrderBy(pair => pair.Key))
        {
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = cone, InstanceCount = trees.Count };
            var node = new MultiMeshInstance3D { Name = $"Trees{column}_{row}", Multimesh = multi, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            terrain.ColumnAt(column).AddChild(node);
            _groups.Add((node, [.. trees]));
        }

        Refresh(terrain.Ground!);
    }

    /// <summary>Sets each tree's height from the ground and the custom box of each group.</summary>
    /// <remarks>
    /// <para>Purpose: Trees stand on the drawn ground, so they move when the relief changes.</para>
    /// <para>When to use: After the build and after the relief changes.</para>
    /// <para>Expected outcome: Every tree stands on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach ((MultiMeshInstance3D node, ImmutableArray<WorldPoint> trees) in _groups)
        {
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float minZ = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            float maxZ = float.MinValue;
            for (int index = 0; index < trees.Length; index++)
            {
                var position = new Vector3((float)trees[index].X, (float)ground.HeightAt(trees[index].X, trees[index].Z) + (TreeHeight / 2f), (float)trees[index].Z);
                node.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity, position));
                minX = Math.Min(minX, position.X);
                minY = Math.Min(minY, position.Y);
                minZ = Math.Min(minZ, position.Z);
                maxX = Math.Max(maxX, position.X);
                maxY = Math.Max(maxY, position.Y);
                maxZ = Math.Max(maxZ, position.Z);
            }

            node.CustomAabb = new Aabb(new Vector3(minX - 1f, minY - 1f, minZ - 1f), new Vector3(maxX - minX + 2f, maxY - minY + 2f, maxZ - minZ + 2f));
        }
    }
}
