using AgentWars.Core.Logging;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the borders, roads and railways that lie on the ground, as ribbons.</summary>
/// <remarks>
/// <para>Purpose: Makes a mesh for each tile and kind that the camera sees and the zoom shows, as a child of the terrain column that holds the tile, so that it moves with the map. Meshes stay once they are made and are hidden when they are not wanted.</para>
/// <para>When to use: Made on the main thread when the worker's <see cref="GroundLineSet"/> is ready, then updated each frame by <see cref="MapDetails"/>.</para>
/// <para>Expected outcome: Lines under the hex marks, since the line shader fades out where a mark covers its pixel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class GroundLineLayer : IGroundLayer, IPaletteLayer, IDisposable
{
    /// <summary>The most meshes that one frame may make.</summary>
    /// <remarks>
    /// <para>Purpose: Making a mesh uploads its arrays, and many in one frame would stall it.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MeshesPerFrame = 2;

    /// <summary>The ground units that a mesh's box reaches beyond its line, for the width of the ribbon.</summary>
    /// <remarks>
    /// <para>Purpose: The shader moves the vertices across the line, which the engine's culling does not know. At the middle view a ribbon is well under one unit wide.</para>
    /// <para>When to use: By <see cref="BoxOf"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float Margin = 3f;

    /// <summary>The terrain, which holds the columns that the meshes hang on.</summary>
    /// <remarks>
    /// <para>Purpose: A tile's mesh is a child of its column.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The terrain given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TerrainView _terrain;

    /// <summary>The tiles and their ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: What there is to draw.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The set given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GroundLineSet _set;

    /// <summary>Decides which tiles of the detail kinds to build and to drop.</summary>
    /// <remarks>
    /// <para>Purpose: State borders, roads and railways are built on request, near the camera.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: A scheduler for the set's tiles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly LineTileScheduler _scheduler;

    /// <summary>The ground that the ribbons of the detail kinds are placed on when they are made.</summary>
    /// <remarks>
    /// <para>Purpose: The worker needs a ground to place the ribbons on. The shader sets the height itself, so the first ground serves for every relief.</para>
    /// <para>When to use: By the worker jobs.</para>
    /// <para>Expected outcome: The ground given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly DrawnGround _ground;

    /// <summary>The ribbons that a worker is making, by kind, column and row.</summary>
    /// <remarks>
    /// <para>Purpose: Each is turned into a mesh on the main thread when it is done.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: One entry for each tile that the scheduler asked for and that has no mesh yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(GroundLineKind Kind, int Column, int Row), (LineTile Tile, Task<GroundLineArrays> Job)> _jobs = [];

    /// <summary>Stops the jobs when the layer is freed.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left must not keep workers busy.</para>
    /// <para>When to use: By <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: Cancelled by <see cref="Dispose"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancel = new();

    /// <summary>The material of each kind that has a ribbon.</summary>
    /// <remarks>
    /// <para>Purpose: One material for each kind, with its style and draw order.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: One entry for each kind that has an entry in the set's arrays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<GroundLineKind, ShaderMaterial> _materials = [];

    /// <summary>The meshes made so far.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a mesh be shown again without being made again.</para>
    /// <para>When to use: By <see cref="Update"/> and <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: One entry for each mesh that was made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(GroundLineKind Kind, int Column, int Row), (MeshInstance3D Node, LineTile Tile)> _instances = [];

    /// <summary>The ground's lowest and highest points, for the boxes of the meshes.</summary>
    /// <remarks>
    /// <para>Purpose: The shader puts each vertex on the terrain, so a mesh's box must hold the whole range of heights.</para>
    /// <para>When to use: By <see cref="BoxOf"/>.</para>
    /// <para>Expected outcome: The range of the ground of the last <see cref="Refresh"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (float Low, float High) _heights;

    /// <summary>The level of the last <see cref="Update"/>, or null before it.</summary>
    /// <remarks>
    /// <para>Purpose: With the footprint, tells when nothing has changed and the work can be skipped.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The level last given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapDetailLevel? _level;

    /// <summary>The footprint of the last <see cref="Update"/>.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="_level"/>.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The footprint last given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private GroundRect _footprint;

    /// <summary>Whether everything wanted was drawn at the last update.</summary>
    /// <remarks>
    /// <para>Purpose: A frame that left meshes for later must run again even when nothing moved.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: False until a frame has made all it wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _complete;

    /// <summary>Whether the lines are switched on.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetShown"/> hides every mesh at once.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: True at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _shown = true;

    /// <summary>Makes the layer.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the material of each kind that has a ribbon.</para>
    /// <para>When to use: On the main thread, after the terrain's textures are set.</para>
    /// <para>Expected outcome: A layer that draws nothing until <see cref="Update"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="set">What the worker made.</param>
    /// <param name="ground">The ground at the time of the call.</param>
    /// <param name="requestDistance">The camera distance past which no tile is asked for, or infinity for a battle.</param>
    public GroundLineLayer(TerrainView terrain, GroundLineSet set, DrawnGround ground, double requestDistance = AgentWars.Presentation.Lines.LineTileScheduler.RequestDistance)
    {
        _terrain = terrain;
        _set = set;
        _ground = ground;
        _scheduler = new LineTileScheduler(set.Tiles, ground.Surface.Frame, requestDistance);
        Refresh(ground);
    }

    /// <summary>Sets the boxes of the meshes for a new height of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The meshes are flat, so a change of relief needs no new mesh, only a new box.</para>
    /// <para>When to use: By <see cref="MapScene"/> when the relief changes.</para>
    /// <para>Expected outcome: Every mesh's box holds the ground's whole range of heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground at the new relief.</param>
    public void Refresh(DrawnGround ground)
    {
        _heights = ((float)ground.MinHeight - 1f, (float)ground.MaxHeight + 1f);
        foreach ((MeshInstance3D node, LineTile tile) in _instances.Values)
        {
            node.CustomAabb = BoxOf(tile);
        }
    }

    /// <summary>Styles every line material again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A palette change recolors the lines that are already built.</para>
    /// <para>When to use: By the scene, after the palette changed.</para>
    /// <para>Expected outcome: Each material of this layer holds the style of its kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Repaint()
    {
        foreach ((GroundLineKind kind, ShaderMaterial material) in _materials)
        {
            GroundLineMaterials.Style(material, kind);
        }
    }

    /// <summary>Switches every line on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client hide the lines as a whole.</para>
    /// <para>When to use: By <see cref="MapDetails.SetShown"/>.</para>
    /// <para>Expected outcome: Hidden meshes until the next <see cref="Update"/> shows the wanted ones again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw the lines.</param>
    public void SetShown(bool shown)
    {
        _shown = shown;
        _level = null;
    }

    /// <summary>Shows the meshes that the view wants, and makes the ones that are missing.</summary>
    /// <remarks>
    /// <para>Purpose: A kind shows when the level says so, and only the tiles near the footprint are wanted. National borders are made from ribbons that are ready. The detail kinds are built on request by a worker, as the scheduler decides, and a finished ribbon becomes a mesh here. At most <see cref="MeshesPerFrame"/> meshes are made in one frame.</para>
    /// <para>When to use: Each frame, with the camera's view.</para>
    /// <para>Expected outcome: True when every wanted mesh is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">What the zoom shows.</param>
    /// <param name="footprint">The ground in view.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="middle">The middle of the view on the ground.</param>
    public bool Update(MapDetailLevel level, GroundRect footprint, double distance, (double X, double Z) middle)
    {
        if (_complete && _jobs.Count == 0 && level == _level && footprint == _footprint)
        {
            return true;
        }

        _level = level;
        _footprint = footprint;
        _complete = true;
        int made = 0;
        LineTileStep step = _scheduler.Plan(level, footprint, distance, middle.X, middle.Z);
        foreach (LineTile tile in step.Drop)
        {
            if (_instances.Remove((tile.Kind, tile.Column, tile.Row), out (MeshInstance3D Node, LineTile Tile) gone) && GodotObject.IsInstanceValid(gone.Node))
            {
                gone.Node.QueueFree();
            }
        }

        CancellationToken token = _cancel.Token;
        foreach (LineTile tile in step.Build)
        {
            _jobs[(tile.Kind, tile.Column, tile.Row)] = (tile, Task.Run(() => GroundLineArrays.From(LineMesh.Build(_ground, tile)), token));
        }

        foreach (((GroundLineKind, int, int) key, (LineTile tile, Task<GroundLineArrays> job)) in _jobs.ToArray())
        {
            if (!job.IsCompleted)
            {
                continue;
            }

            if (made >= MeshesPerFrame)
            {
                _complete = false;
                continue;
            }

            _jobs.Remove(key);
            _scheduler.Built(tile);
            if (job.IsFaulted)
            {
                GameLog.Error(job.Exception!.GetBaseException(), "A tile of the map's lines could not be built, so it shows none.");
            }

            if (job.IsCompletedSuccessfully && job.Result.Indices.Length > 0)
            {
                _instances[key] = (Make(tile, job.Result), tile);
                made++;
            }
        }

        HashSet<(GroundLineKind, int, int)> wanted = [];
        foreach (NearTile near in _set.Tiles.Near(footprint))
        {
            LineTile tile = near.Tile;
            var key = (tile.Kind, tile.Column, tile.Row);
            if (!_shown || !level.ShowsKind(tile.Kind))
            {
                continue;
            }

            if (_instances.TryGetValue(key, out (MeshInstance3D Node, LineTile Tile) existing))
            {
                existing.Node.Visible = true;
                wanted.Add(key);
            }
            else if (_set.Arrays.TryGetValue(key, out GroundLineArrays? arrays))
            {
                if (made < MeshesPerFrame)
                {
                    _instances[key] = (Make(tile, arrays), tile);
                    wanted.Add(key);
                    made++;
                }
                else
                {
                    _complete = false;
                }
            }
        }

        foreach (((GroundLineKind, int, int) key, (MeshInstance3D node, _)) in _instances)
        {
            if (!wanted.Contains(key))
            {
                node.Visible = false;
            }
        }

        return _complete && !(step.Missing && _shown);
    }

    /// <summary>Frees every mesh.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left must not keep its meshes.</para>
    /// <para>When to use: When the map is left.</para>
    /// <para>Expected outcome: Every mesh is queued to be freed, and the layer holds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _cancel.Cancel();
        foreach ((MeshInstance3D node, _) in _instances.Values)
        {
            if (GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }

        _instances.Clear();
        _cancel.Dispose();
    }

    /// <summary>Makes the mesh of one tile and kind.</summary>
    /// <remarks>
    /// <para>Purpose: A child of the tile's terrain column, with the kind's material and no shadow.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The new node, in the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tile">The tile.</param>
    /// <param name="arrays">Its ribbons.</param>
    private MeshInstance3D Make(LineTile tile, GroundLineArrays arrays)
    {
        ArrayMesh? shape = arrays.ToMesh();
        var node = new MeshInstance3D
        {
            Name = $"{tile.Kind}{tile.Column}_{tile.Row}",
            Mesh = shape,
            MaterialOverride = MaterialOf(tile.Kind),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = BoxOf(tile),
        };
        GC.KeepAlive(shape);
        _terrain.ColumnAt(tile.Column).AddChild(node);
        return node;
    }

    /// <summary>Gives the material of a kind, making it on first use.</summary>
    /// <remarks>
    /// <para>Purpose: A material copies the terrain's textures and numbers when it is made, so it is made when the first mesh of its kind is.</para>
    /// <para>When to use: By <see cref="Make"/>.</para>
    /// <para>Expected outcome: The kind's one material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    private ShaderMaterial MaterialOf(GroundLineKind kind)
    {
        if (!_materials.TryGetValue(kind, out ShaderMaterial? material))
        {
            _materials[kind] = material = GroundLineMaterials.Create(_terrain, kind);
        }

        return material;
    }

    /// <summary>Gives the box of a tile's mesh.</summary>
    /// <remarks>
    /// <para>Purpose: The mesh is flat, so the engine would cull it by a box with no height. The box holds the ground's heights and a margin for the ribbon's width.</para>
    /// <para>When to use: When a mesh is made and when the relief changes.</para>
    /// <para>Expected outcome: A box that holds the tile's pieces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tile">The tile.</param>
    private Aabb BoxOf(LineTile tile) => new(
        new Vector3((float)tile.Bounds.MinX - Margin, _heights.Low, (float)tile.Bounds.MinZ - Margin),
        new Vector3((float)(tile.Bounds.MaxX - tile.Bounds.MinX) + (2f * Margin), _heights.High - _heights.Low, (float)(tile.Bounds.MaxZ - tile.Bounds.MinZ) + (2f * Margin)));
}
