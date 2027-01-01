using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the terrain hints.</summary>
/// <remarks>
/// <para>Purpose: One <c>MultiMesh</c> for each terrain chunk and hint kind that has instances, as a child of its column, drawn by <c>hint.gdshader</c>, <c>hint_lined.gdshader</c> or <c>hint_city.gdshader</c> with each instance's own value in its color. Hints cast no shadows and take no click. They stand on the drawn ground, so they move when the relief changes, and each group has a custom box because the engine cannot see that the ground raises its instances. A hex that the seat has not explored has none, and a change of the explored hexes rebuilds only the groups of the hexes that changed. A kind shows only up to its camera distance.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once, <see cref="Hide"/> when the explored hexes change, <see cref="Refresh"/> after the relief changes and <see cref="ShowFor"/> each frame.</para>
/// <para>Expected outcome: The hints of <see cref="HintKinds"/> on every explored hex that has them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HintLayer : IGroundLayer, IPaletteLayer, ILookSwitchLayer
{
    /// <summary>The terrain that the hints stand on, or null before <see cref="Build"/>.</summary>
    private TerrainView? _terrain;

    /// <summary>The cells that have hints, and the cells whose center keeps no hint.</summary>
    private HintGround _ground = new([], [], new Dictionary<HexCell, HintLevel>(), new HashSet<HexCell>());

    /// <summary>The cells whose hints are left out now.</summary>
    private HashSet<HexCell> _hidden = [];

    /// <summary>The spots of each cell and kind, made when the cell first shows.</summary>
    private readonly Dictionary<(HexCell Cell, HintKind Kind), ImmutableArray<HintSpot>> _spots = [];

    /// <summary>The terrain chunk of each group's spots, with the cell of each spot.</summary>
    private readonly Dictionary<(int Column, int Row, HintKind Kind, int Variant), List<(HexCell Cell, HintSpot Spot)>> _members = [];

    /// <summary>The groups that stand now.</summary>
    private readonly Dictionary<(int Column, int Row, HintKind Kind, int Variant), (MultiMeshInstance3D Node, ImmutableArray<HintSpot> Spots)> _groups = [];

    /// <summary>The meshes, one for each kind and heap shape.</summary>
    private readonly Dictionary<(HintKind Kind, int Variant), ArrayMesh> _meshes = [];

    /// <summary>The material of blocks and rubble, which draws their lines and marks them for the streets, roads and railways to leave out.</summary>
    private readonly Lazy<ShaderMaterial> _cityMaterial = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint_city.gdshader") });

    /// <summary>The material of the heaps, which lights some of their sides as cinders.</summary>
    private readonly RubbleCinderMaterial _rubble = new();

    /// <summary>The material of the other kinds with sides, which draws their lines.</summary>
    private readonly Lazy<ShaderMaterial> _material = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint_lined.gdshader") });

    /// <summary>The material of the kinds that <see cref="HintKinds.ShadesSides"/> leaves out, at the full color all over.</summary>
    private readonly Lazy<ShaderMaterial> _flatMaterial = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint.gdshader") });

    /// <summary>Whether each kind is shown now.</summary>
    private readonly Dictionary<HintKind, bool> _shown = [];

    /// <summary>The distance that <see cref="ShowFor"/> was last given.</summary>
    private double _distance = double.NaN;

    /// <summary>The width and depth of a block in world units on the world map.</summary>
    private const float BlockWidth = (float)HintKinds.BlockWidth;

    /// <summary>How much wider a block is than <see cref="BlockWidth"/>, which a battle sets for its larger cells.</summary>
    private float _blockWidthScale = 1f;

    /// <summary>Every hint kind, read once so that a zoom allocates nothing per frame.</summary>
    private static readonly HintKind[] AllKinds = Enum.GetValues<HintKind>();

    /// <summary>The materials of every hint, which dimming gives the cell textures.</summary>
    public IReadOnlyList<ShaderMaterial> Materials => [_material.Value, _flatMaterial.Value, _cityMaterial.Value, _rubble.Value];

    /// <summary>Places the hints and adds the multimeshes to their columns.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="HintPlacement"/> to every hex that has hints and is explored, then groups the spots by column, chunk row and kind.</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: Multimesh nodes under the terrain columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="ground">The cells that have hints, and the cells that keep their center free.</param>
    /// <param name="hidden">The cells whose hints are left out from the start, because the seat has not explored them.</param>
    public void Build(TerrainView terrain, HintGround ground, HashSet<HexCell> hidden)
    {
        terrain.Weather.Register(_material.Value);
        terrain.Weather.Register(_flatMaterial.Value);
        terrain.Weather.Register(_cityMaterial.Value);
        terrain.Weather.Register(_rubble.Value);
        _terrain = terrain;
        terrain.RegisterHazeMaterial(_material.Value);
        terrain.RegisterHazeMaterial(_flatMaterial.Value);
        terrain.RegisterHazeMaterial(_cityMaterial.Value);
        terrain.RegisterHazeMaterial(_rubble.Value);
        _ground = ground;
        _hidden = [.. ground.Cells.Select(entry => entry.Cell)];
        Hide(hidden);
    }

    /// <summary>Leaves out the hints of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A hint tells its terrain, so a hex that the seat has not explored has none. Only the groups of the hexes whose state changed are made again.</para>
    /// <para>When to use: When a view arrives, with the unexplored hexes. It does nothing when the set is the one already drawn.</para>
    /// <para>Expected outcome: Only the hints of the other hexes stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hidden">The hexes whose hints are left out.</param>
    public void Hide(HashSet<HexCell> hidden)
    {
        if (_terrain is null)
        {
            return;
        }

        HashSet<HexCell> changed = [.. _hidden];
        changed.SymmetricExceptWith(hidden);
        if (changed.Count == 0)
        {
            return;
        }

        _hidden = hidden;
        MapSurface surface = _terrain.Ground!.Surface;
        SurfaceFrame frame = surface.Frame;
        HashSet<HexCell> coinCells = [.. _ground.KeepFree];
        HashSet<(int, int, HintKind, int)> touched = [];
        foreach ((HexCell cell, AgentWars.Core.Terrain.TerrainKind terrain) in _ground.Cells.Where(entry => changed.Contains(entry.Cell)))
        {
            foreach ((HintKind kind, int _) in HintKinds.For(terrain).Where(entry => !LookSwitches.LaunchedOff(LookEffect.Hints) || entry.Kind == HintKind.Tree))
            {
                // A tropical forest's trees stand in the same places as evergreens, and only their model differs.
                HintKind drawn = kind == HintKind.Tree && _ground.Deciduous.Contains(cell) ? HintKind.DeciduousTree : kind;
                if (!_spots.TryGetValue((cell, drawn), out ImmutableArray<HintSpot> spots))
                {
                    WorldPoint? coin = coinCells.Contains(cell) ? frame.WorldAt(HexGrid.Center(cell)) : null;
                    spots = HintPlacement.Place(surface, cell, coin, kind, _ground.Levels.GetValueOrDefault(cell, HintLevel.Medium));
                    _spots[(cell, drawn)] = spots;
                    foreach (HintSpot spot in spots)
                    {
                        AddMember(frame, cell, drawn, spot);
                    }
                }

                foreach (HintSpot spot in spots)
                {
                    touched.Add(GroupOf(frame, drawn, spot));
                }
            }
        }

        foreach ((int Column, int Row, HintKind Kind, int Variant) key in touched.OrderBy(key => key))
        {
            Rebuild(key);
        }

        _distance = double.NaN;
    }

    /// <summary>Gives the group that a spot belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: A group is one terrain chunk, kind and heap shape, as a child of its column.</para>
    /// <para>When to use: By <see cref="Hide"/>, <see cref="ShowBlocks"/> and <see cref="AddMember"/>.</para>
    /// <para>Expected outcome: The column, chunk row and kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="spot">The spot.</param>
    private static (int Column, int Row, HintKind Kind, int Variant) GroupOf(SurfaceFrame frame, HintKind kind, HintSpot spot)
    {
        int row = Math.Clamp((int)Math.Floor(((spot.Point.Z / frame.WorldDepth) + 0.5) * TerrainColumns.Count), 0, TerrainColumns.Count - 1);
        return (TerrainColumns.IndexOf(frame, spot.Point.X), row, kind, spot.Variant);
    }

    /// <summary>Adds a spot to the member list of its group.</summary>
    /// <remarks>
    /// <para>Purpose: The members of a group are the spots of every hex that could show in it.</para>
    /// <para>When to use: When a hex's spots are placed or its blocks change.</para>
    /// <para>Expected outcome: The spot is in its group's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="cell">The hex of the spot.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="spot">The spot.</param>
    private void AddMember(SurfaceFrame frame, HexCell cell, HintKind kind, HintSpot spot)
    {
        (int, int, HintKind, int) key = GroupOf(frame, kind, spot);
        if (!_members.TryGetValue(key, out List<(HexCell, HintSpot)>? list))
        {
            list = [];
            _members[key] = list;
        }

        list.Add((cell, spot));
    }

    /// <summary>Sets the blocks of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The blocks of a match's urban cells change with the explored hexes and the lost cities. Only the groups of chunks where a hex's set changed are made again.</para>
    /// <para>When to use: When a view arrives, with the hexes whose blocks changed.</para>
    /// <para>Expected outcome: The hexes show the given blocks, and an empty array removes a hex's blocks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="blocks">The new spots of each changed hex.</param>
    /// <param name="widthScale">How much wider than a world-map block these blocks are: 1, or <see cref="HintKinds.BattleBlockScale"/> in a battle.</param>
    public void ShowBlocks(IReadOnlyDictionary<HexCell, UrbanBlocks> blocks, double widthScale = 1.0)
    {
        _blockWidthScale = (float)widthScale;
        if (_terrain is null || blocks.Count == 0 || LookSwitches.LaunchedOff(LookEffect.Blocks))
        {
            return;
        }

        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        HashSet<(int Column, int Row, HintKind Kind, int Variant)> touched = [];
        foreach ((HexCell cell, UrbanBlocks urban) in blocks)
        {
            Replace(frame, cell, HintKind.Block, urban.Standing, touched);
            Replace(frame, cell, HintKind.Rubble, urban.Fallen, touched);
        }

        foreach ((int Column, int Row, HintKind Kind, int Variant) key in touched.OrderBy(key => key))
        {
            Rebuild(key);
        }
    }

    /// <summary>Swaps the spots of one kind in one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks and rubble change a hex the same way, so one step serves both.</para>
    /// <para>When to use: By <see cref="ShowBlocks"/>.</para>
    /// <para>Expected outcome: The old spots leave their groups, the new ones join theirs, and the groups to make again are added to <paramref name="touched"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="kind">Block or rubble.</param>
    /// <param name="spots">The new spots.</param>
    /// <param name="touched">The groups that change.</param>
    private void Replace(SurfaceFrame frame, HexCell cell, HintKind kind, ImmutableArray<HintSpot> spots, HashSet<(int Column, int Row, HintKind Kind, int Variant)> touched)
    {
        if (_spots.TryGetValue((cell, kind), out ImmutableArray<HintSpot> before))
        {
            foreach (HintSpot spot in before)
            {
                (int, int, HintKind, int) key = GroupOf(frame, kind, spot);
                _members[key].RemoveAll(member => member.Cell == cell);
                touched.Add(key);
            }
        }

        _spots[(cell, kind)] = spots;
        foreach (HintSpot spot in spots)
        {
            AddMember(frame, cell, kind, spot);
            touched.Add(GroupOf(frame, kind, spot));
        }
    }

    /// <summary>Gives the material of a kind.</summary>
    /// <param name="kind">The kind.</param>
    private ShaderMaterial MaterialOf(HintKind kind) => kind switch
    {
        HintKind.Block => _cityMaterial.Value,
        HintKind.Rubble => _rubble.Value,
        _ => HintKinds.ShadesSides(kind) ? _material.Value : _flatMaterial.Value,
    };

    /// <summary>Makes one group again from the spots of its explored hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the old node and makes a new one, or none when no explored hex has a spot there.</para>
    /// <para>When to use: By <see cref="Hide"/>.</para>
    /// <para>Expected outcome: The group matches the hidden set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The column, chunk row, kind and heap shape of the group.</param>
    private void Rebuild((int Column, int Row, HintKind Kind, int Variant) key)
    {
        if (_groups.Remove(key, out (MultiMeshInstance3D Node, ImmutableArray<HintSpot> Spots) old))
        {
            old.Node.GetParent()?.RemoveChild(old.Node);
            old.Node.QueueFree();
        }

        ImmutableArray<HintSpot> visible = [.. _members[key].Where(member => !_hidden.Contains(member.Cell)).Select(member => member.Spot)];
        if (visible.IsEmpty)
        {
            return;
        }

        if (!_meshes.TryGetValue((key.Kind, key.Variant), out ArrayMesh? mesh))
        {
            mesh = HintMeshes.Of(key.Kind, key.Variant);
            _meshes[(key.Kind, key.Variant)] = mesh;
        }

        bool heaps = key.Kind == HintKind.Rubble;
        if (heaps)
        {
            _rubble.Paint();
        }

        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = heaps, Mesh = mesh, InstanceCount = visible.Length };
        Color baseColor = LinearOf(HintKinds.ColorOf(key.Kind));
        for (int index = 0; index < visible.Length; index++)
        {
            float shade = 1f + (float)visible[index].Shade;
            multi.SetInstanceColor(index, new Color(baseColor.R * shade, baseColor.G * shade, baseColor.B * shade));
            if (heaps)
            {
                multi.SetInstanceCustomData(index, new Color((float)RubbleCinders.Seed(visible[index]), 0f, 0f, 0f));
            }
        }

        var node = new MultiMeshInstance3D { Name = $"Hints{key.Kind}{key.Variant}_{key.Column}_{key.Row}", Multimesh = multi, MaterialOverride = MaterialOf(key.Kind), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = ShownAt(key.Kind) };
        GC.KeepAlive(multi);
        if (HintKinds.ShadesSides(key.Kind))
        {
            // The lines fade by the model's real size on screen, and a level's height scale alone is not its height.
            node.SetInstanceShaderParameter("height_share", HintKinds.HeightShare(key.Kind));
        }
        _terrain!.ColumnAt(key.Column).AddChild(node);
        Place(node, key.Kind, visible, _terrain.Ground!, BlockWidth * _blockWidthScale);
        _groups[key] = (node, visible);
    }

    /// <summary>Colors every group of hints again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: Each instance's color is the hint kind's palette color with a shade, so a palette change makes the groups again from the spots they hold.</para>
    /// <para>When to use: By the scene, after the palette changed.</para>
    /// <para>Expected outcome: Every group shows the new colors. Nothing happens before the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Repaint()
    {
        foreach ((int, int, HintKind, int) key in _groups.Keys.ToArray())
        {
            Rebuild(key);
        }
    }

    /// <summary>Sets each hint's height from the ground and the custom box of each group.</summary>
    /// <remarks>
    /// <para>Purpose: Hints stand on the drawn ground, so they move when the relief changes.</para>
    /// <para>When to use: After the build and after the relief changes.</para>
    /// <para>Expected outcome: Every hint stands on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach (((int _, int _, HintKind kind, int _), (MultiMeshInstance3D node, ImmutableArray<HintSpot> spots)) in _groups)
        {
            Place(node, kind, spots, ground, BlockWidth * _blockWidthScale);
        }
    }

    /// <summary>Stands one group's hints on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Refresh"/> for every group and by <see cref="Rebuild"/> for the one group it makes, so a turn that changes a few hexes does not move every hint of the map again.</para>
    /// <para>When to use: After a group is made, and for every group when the relief changes.</para>
    /// <para>Expected outcome: Each instance stands at its spot's ground height, and the node's box holds them all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The group's node.</param>
    /// <param name="kind">The group's kind.</param>
    /// <param name="spots">The group's visible spots, in instance order.</param>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="blockWidth">The width of a block in world units, for the blocks.</param>
    private static void Place(MultiMeshInstance3D node, HintKind kind, ImmutableArray<HintSpot> spots, DrawnGround ground, float blockWidth)
    {
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float minZ = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        float maxZ = float.MinValue;
        for (int index = 0; index < spots.Length; index++)
        {
            HintSpot spot = spots[index];
            var origin = new Vector3((float)spot.Point.X, (float)ground.HeightAt(spot.Point.X, spot.Point.Z), (float)spot.Point.Z);
            node.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity.Rotated(Vector3.Up, (float)spot.Yaw).ScaledLocal(kind is HintKind.Block or HintKind.Rubble ? new Vector3(blockWidth * (float)(spot.Width * spot.StretchX), (float)(spot.Scale * spot.Height), blockWidth * (float)(spot.Width * spot.StretchZ)) : new Vector3((float)spot.Scale, (float)(spot.Scale * spot.Height), (float)spot.Scale)), origin));
            // A block or a heap can be wider than it is high, as in a battle, so its turned footprint's half diagonal bounds it too.
            float tall = (float)(spot.Scale * spot.Height);
            float reach = kind is HintKind.Block or HintKind.Rubble ? Math.Max(tall, blockWidth * (float)spot.Width * 0.71f) : Math.Max(tall, (float)spot.Scale);
            minX = Math.Min(minX, origin.X - reach);
            minY = Math.Min(minY, origin.Y);
            minZ = Math.Min(minZ, origin.Z - reach);
            maxX = Math.Max(maxX, origin.X + reach);
            maxY = Math.Max(maxY, origin.Y + reach);
            maxZ = Math.Max(maxZ, origin.Z + reach);
        }

        node.CustomAabb = new Aabb(new Vector3(minX - 1f, minY - 1f, minZ - 1f), new Vector3(maxX - minX + 2f, maxY - minY + 2f, maxZ - minZ + 2f));
    }

    /// <summary>Shows the kinds that belong to a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: Small hints are lost at far views and cost frame time there. Only a kind whose answer changed is touched.</para>
    /// <para>When to use: Each frame, with the camera's distance.</para>
    /// <para>Expected outcome: Each group is visible up to its kind's distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cameraDistance">The camera's distance from its target.</param>
    public void ShowFor(double cameraDistance)
    {
        if (cameraDistance == _distance)
        {
            return;
        }

        _distance = cameraDistance;
        foreach (HintKind kind in AllKinds)
        {
            bool shown = cameraDistance <= HintKinds.ShownUntil(kind);
            if (_shown.TryGetValue(kind, out bool before) && before == shown)
            {
                continue;
            }

            _shown[kind] = shown;
            SetVisible(kind);
        }
    }

    /// <summary>Shows or hides the groups of one kind by the distance and the switches.</summary>
    /// <param name="kind">The kind.</param>
    private void SetVisible(HintKind kind)
    {
        foreach (((int _, int _, HintKind groupKind, int _), (MultiMeshInstance3D node, _)) in _groups)
        {
            if (groupKind == kind)
            {
                node.Visible = ShownAt(kind);
            }
        }
    }

    /// <summary>Holds the cinders of the heaps steady while motion is reduced.</summary>
    /// <param name="reduced">Whether motion is reduced.</param>
    public void Glow(bool reduced) => _rubble.Steady(reduced);

    /// <summary>Shows or hides the hints and the blocks for the MAP EFFECTS rows.</summary>
    /// <remarks>
    /// <para>Purpose: Spots are made for every kind that the launch option allows, so a row only shows or hides the groups that already exist.</para>
    /// <para>When to use: By the scene, after a row changed.</para>
    /// <para>Expected outcome: Hints show only with the Terrain hints row on, blocks and rubble only with the Urban blocks and rubble row on, and trees always.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        foreach (HintKind kind in AllKinds)
        {
            SetVisible(kind);
        }

        _rubble.ApplySwitches();
    }

    /// <summary>Tells whether the MAP EFFECTS rows allow a kind of hint.</summary>
    /// <param name="kind">The kind.</param>
    private static bool Allowed(HintKind kind) => kind switch
    {
        HintKind.Tree or HintKind.DeciduousTree => true,
        HintKind.Block or HintKind.Rubble => LookSwitches.IsOn(LookEffect.Blocks),
        _ => LookSwitches.IsOn(LookEffect.Hints),
    };

    /// <summary>Tells whether a kind is shown at the last distance.</summary>
    /// <remarks>
    /// <para>Purpose: A group made after <see cref="ShowFor"/> starts with the right visibility.</para>
    /// <para>When to use: By <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: True until a distance says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private bool ShownAt(HintKind kind) => Allowed(kind) && (!_shown.TryGetValue(kind, out bool shown) || shown);

    /// <summary>Gives a color as the engine's linear color.</summary>
    /// <remarks>
    /// <para>Purpose: An instance color is read as linear light, and the table holds sRGB.</para>
    /// <para>When to use: By <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: The same color in linear light.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The sRGB color.</param>
    private static Color LinearOf(RgbColor color) => new Color(color.R / 255f, color.G / 255f, color.B / 255f).SrgbToLinear();
}
