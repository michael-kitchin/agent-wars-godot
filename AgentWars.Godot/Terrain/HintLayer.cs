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

    /// <summary>The spots of each cell, kind and merge step, made when the cell first shows.</summary>
    private readonly Dictionary<(HexCell Cell, HintKind Kind, int Step), ImmutableArray<HintSpot>> _spots = [];

    /// <summary>The terrain chunk of each group's spots, with the cell of each spot.</summary>
    private readonly Dictionary<HintGroupKey, List<(HexCell Cell, HintSpot Spot)>> _members = [];

    /// <summary>The groups that stand now.</summary>
    private readonly Dictionary<HintGroupKey, (MultiMeshInstance3D Node, ImmutableArray<HintSpot> Spots)> _groups = [];

    /// <summary>The meshes, one for each kind and heap shape.</summary>
    private readonly Dictionary<(HintKind Kind, int Variant), ArrayMesh> _meshes = [];

    /// <summary>The material of blocks and rubble, which draws their lines and marks them for the streets, roads and railways to leave out.</summary>
    private Lazy<ShaderMaterial> _cityMaterial = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint_city.gdshader") });

    /// <summary>The material of the heaps, which lights some of their sides as cinders.</summary>
    private RubbleCinderMaterial _rubble = new();

    /// <summary>The material of the other kinds with sides, which draws their lines.</summary>
    private readonly Lazy<ShaderMaterial> _material = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint_lined.gdshader") });

    /// <summary>The material of the kinds that <see cref="HintKinds.ShadesSides"/> leaves out, at the full color all over.</summary>
    private readonly Lazy<ShaderMaterial> _flatMaterial = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint.gdshader") });

    /// <summary>Whether each kind is shown now.</summary>
    private readonly Dictionary<HintKind, bool> _shown = [];

    /// <summary>Which merge steps show, at rest step 1 until the city view says otherwise.</summary>
    private CityMergeBlend _merge = new();

    /// <summary>Whether blocks and rubble are drawn with the shaders that can blend merge steps.</summary>
    private bool _merges;

    /// <summary>The distance that <see cref="ShowFor"/> was last given.</summary>
    private double _distance = double.NaN;

    /// <summary>The width and depth of a block in world units on the world map.</summary>
    internal const float BlockWidth = (float)HintKinds.BlockWidth;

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
        HashSet<HintGroupKey> touched = [];
        foreach ((HexCell cell, AgentWars.Core.Terrain.TerrainKind terrain) in _ground.Cells.Where(entry => changed.Contains(entry.Cell)))
        {
            foreach ((HintKind kind, int _) in HintKinds.For(terrain).Where(entry => !LookSwitches.LaunchedOff(LookEffect.Hints) || entry.Kind == HintKind.Tree))
            {
                // A tropical forest's trees stand in the same places as evergreens, and only their model differs.
                HintKind drawn = kind == HintKind.Tree && _ground.Deciduous.Contains(cell) ? HintKind.DeciduousTree : kind;
                if (!_spots.TryGetValue((cell, drawn, 1), out ImmutableArray<HintSpot> spots))
                {
                    WorldPoint? coin = coinCells.Contains(cell) ? frame.WorldAt(HexGrid.Center(cell)) : null;
                    spots = HintPlacement.Place(surface, cell, coin, kind, _ground.Levels.GetValueOrDefault(cell, HintLevel.Medium));
                    _spots[(cell, drawn, 1)] = spots;
                    foreach (HintSpot spot in spots)
                    {
                        AddMember(frame, cell, GroupOf(frame, drawn, spot, 1), spot);
                    }
                }

                foreach (HintSpot spot in spots)
                {
                    touched.Add(GroupOf(frame, drawn, spot, 1));
                }
            }
        }

        foreach (HintGroupKey key in touched.OrderBy(key => key))
        {
            Rebuild(key);
        }

        _distance = double.NaN;
    }

    /// <summary>Gives the group that a spot belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: A group is one terrain chunk, kind, heap shape and merge step, as a child of its column.</para>
    /// <para>When to use: By <see cref="Hide"/>, <see cref="ShowBlocks"/> and <see cref="AddMember"/>.</para>
    /// <para>Expected outcome: The key of the spot's group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="spot">The spot.</param>
    /// <param name="step">The merge step.</param>
    private static HintGroupKey GroupOf(SurfaceFrame frame, HintKind kind, HintSpot spot, int step)
    {
        int row = Math.Clamp((int)Math.Floor(((spot.Point.Z / frame.WorldDepth) + 0.5) * TerrainColumns.Count), 0, TerrainColumns.Count - 1);
        return new HintGroupKey(TerrainColumns.IndexOf(frame, spot.Point.X), row, kind, spot.Variant, step);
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
    /// <param name="key">The spot's group.</param>
    /// <param name="spot">The spot.</param>
    private void AddMember(SurfaceFrame frame, HexCell cell, HintGroupKey key, HintSpot spot)
    {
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
    /// <param name="step">The merge step of the spots, 1 for single blocks.</param>
    public void ShowBlocks(IReadOnlyDictionary<HexCell, UrbanBlocks> blocks, double widthScale = 1.0, int step = 1)
    {
        _blockWidthScale = (float)widthScale;
        if (_terrain is null || blocks.Count == 0 || LookSwitches.LaunchedOff(LookEffect.Blocks))
        {
            return;
        }

        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        HashSet<HintGroupKey> touched = [];
        foreach ((HexCell cell, UrbanBlocks urban) in blocks)
        {
            Replace(frame, (cell, HintKind.Block, step), urban.Standing, touched);
            Replace(frame, (cell, HintKind.Rubble, step), urban.Fallen, touched);
        }

        foreach (HintGroupKey key in touched.OrderBy(key => key))
        {
            Rebuild(key);
        }
    }

    /// <summary>Swaps the spots of one kind in one hex at one step.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks and rubble change a hex the same way, so one step serves both.</para>
    /// <para>When to use: By <see cref="ShowBlocks"/>.</para>
    /// <para>Expected outcome: The old spots leave their groups, the new ones join theirs, and the groups to make again are added to <paramref name="touched"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="set">The hex, block or rubble, and the merge step.</param>
    /// <param name="spots">The new spots.</param>
    /// <param name="touched">The groups that change.</param>
    private void Replace(SurfaceFrame frame, (HexCell Cell, HintKind Kind, int Step) set, ImmutableArray<HintSpot> spots, HashSet<HintGroupKey> touched)
    {
        if (_spots.TryGetValue(set, out ImmutableArray<HintSpot> before))
        {
            foreach (HintSpot spot in before)
            {
                HintGroupKey key = GroupOf(frame, set.Kind, spot, set.Step);
                _members[key].RemoveAll(member => member.Cell == set.Cell);
                touched.Add(key);
            }
        }

        _spots[set] = spots;
        foreach (HintSpot spot in spots)
        {
            HintGroupKey key = GroupOf(frame, set.Kind, spot, set.Step);
            AddMember(frame, set.Cell, key, spot);
            touched.Add(key);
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
    /// <param name="key">The group.</param>
    private void Rebuild(HintGroupKey key)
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
        HintGroupPlacer.Paint(multi, key.Kind, visible);

        var node = new MultiMeshInstance3D { Name = $"Hints{key.Kind}{key.Variant}_{key.Column}_{key.Row}{(key.Step > 1 ? $"_{key.Step}" : string.Empty)}", Multimesh = multi, MaterialOverride = MaterialOf(key.Kind), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = ShownAt(key) };
        GC.KeepAlive(multi);
        if (_merges && key.Kind is HintKind.Block or HintKind.Rubble)
        {
            Blend(node, key.Step);
        }

        if (HintKinds.ShadesSides(key.Kind))
        {
            // The lines fade by the model's real size on screen, and a level's height scale alone is not its height.
            node.SetInstanceShaderParameter("height_share", HintKinds.HeightShare(key.Kind));
        }
        _terrain!.ColumnAt(key.Column).AddChild(node);
        HintGroupPlacer.Place(node, key.Kind, visible, _terrain.Ground!, BlockWidth * _blockWidthScale);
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
        foreach (HintGroupKey key in _groups.Keys.ToArray())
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
        foreach ((HintGroupKey key, (MultiMeshInstance3D node, ImmutableArray<HintSpot> spots)) in _groups)
        {
            HintGroupPlacer.Place(node, key.Kind, spots, ground, BlockWidth * _blockWidthScale);
        }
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
        foreach ((HintGroupKey key, (MultiMeshInstance3D node, _)) in _groups)
        {
            if (key.Kind == kind)
            {
                node.Visible = ShownAt(key);
            }
        }
    }

    /// <summary>Draws the blocks and rubble with the shaders that can blend merge steps.</summary>
    /// <remarks>
    /// <para>Purpose: Only the strategic map merges, so a battle keeps the shaders without the blend.</para>
    /// <para>When to use: Before <see cref="Build"/>, which registers the materials.</para>
    /// <para>Expected outcome: The block and rubble materials are the strategic map's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void UseMergingShaders()
    {
        _merges = true;
        _cityMaterial = new(() => new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/hint_city_world.gdshader") });
        _rubble = new("res://Terrain/hint_rubble_world.gdshader");
    }

    /// <summary>Says how a change of merge step is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Reduce motion draws a change of merge step in place.</para>
    /// <para>When to use: When the setting is first read and when it changes.</para>
    /// <para>Expected outcome: The block and rubble materials of the strategic map hold the setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="crossFade">True to fade the two steps in place, and false to sink one and raise the other.</param>
    public void CrossFade(bool crossFade)
    {
        _cityMaterial.Value.SetShaderParameter("cross_fade", crossFade);
        _rubble.Value.SetShaderParameter("cross_fade", crossFade);
    }

    /// <summary>Shows the blocks and rubble of the merge steps that a blend holds.</summary>
    /// <remarks>
    /// <para>Purpose: Every step's groups are built with the board, so a zoom only shows and hides them.</para>
    /// <para>When to use: On each frame of a change of step, and once on the frame that ends it.</para>
    /// <para>Expected outcome: The blocks and rubble of the shown step, and of the leaving one during a change, by the switches and the distance. Other models are not touched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="merge">The blend, which is kept for the groups that are made later.</param>
    public void ShowSteps(CityMergeBlend merge)
    {
        _merge = merge;
        foreach ((HintGroupKey key, (MultiMeshInstance3D node, _)) in _groups)
        {
            if (key.Kind is HintKind.Block or HintKind.Rubble)
            {
                node.Visible = ShownAt(key);
                Blend(node, key.Step);
            }
        }
    }

    /// <summary>Gives a group of blocks or rubble its step's part of the blend.</summary>
    /// <param name="node">The group's node.</param>
    /// <param name="step">The group's step.</param>
    private void Blend(MultiMeshInstance3D node, int step)
    {
        node.SetInstanceShaderParameter("presence", (float)_merge.PresenceOf(step));
        node.SetInstanceShaderParameter("leaving", step == _merge.Leaving ? 1f : 0f);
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

    /// <summary>Tells whether a group is shown: its kind is, and a group of blocks or rubble is of the step that shows.</summary>
    /// <param name="key">The group.</param>
    private bool ShownAt(HintGroupKey key) => ShownAt(key.Kind) && (key.Kind is not (HintKind.Block or HintKind.Rubble) || key.Step == _merge.Shown || key.Step == _merge.Leaving);
}
