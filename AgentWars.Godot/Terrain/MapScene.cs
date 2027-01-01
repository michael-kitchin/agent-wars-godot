using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The terrain and everything on it for one map or battle.</summary>
/// <remarks>
/// <para>Purpose: Holds the terrain view, the cell looks, the picker, the trees and the layers that stand on the ground, and acts on selection and relief. A strategic map and a battle are two scenes of the same class, so they share the shader, the picking and the layers. The map view keeps the strategic scene in memory and hides it while a battle is open.</para>
/// <para>When to use: Add one under the map view, call <see cref="Build"/> once on the main thread.</para>
/// <para>Expected outcome: The ground is drawn with its layers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapScene : Node3D
{
    /// <summary>The terrain view.</summary>
    /// <remarks>
    /// <para>Purpose: The ground and its 16 columns.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TerrainView _terrain = null!;

    /// <summary>The textures of cell looks.</summary>
    /// <remarks>
    /// <para>Purpose: Updated when the selection changes.</para>
    /// <para>When to use: By <see cref="Select"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CellLookLayer _looks = null!;

    /// <summary>The border glow of this scene's terrain.</summary>
    private BorderGlowLayer _glow = null!;

    /// <summary>The picker of this scene's surface.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a ray into a cell.</para>
    /// <para>When to use: By <see cref="PickAt"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SurfacePicker _picker = null!;

    /// <summary>The layers of the scene, which follow the relief, the palette and the MAP EFFECTS rows.</summary>
    private readonly SceneLayers _layers = new();

    /// <summary>The proof's coins and route, or null in a match.</summary>
    private ProofLayer? _proofLayer;

    /// <summary>The trees, which an unexplored hex does not have.</summary>
    private readonly HintLayer _hints = new();

    /// <summary>The content that the scene was built from.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the looks, route and description.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SceneContent _content = null!;

    /// <summary>The clearance lights, or null for a scene with none.</summary>
    public CityLightLayer? Lights => _lights;

    /// <summary>Lets the weather and the clearance lights follow the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Both fade by how much map lies across the view.</para>
    /// <para>When to use: Each frame that the scene is shown, after <see cref="Build"/>.</para>
    /// <para>Expected outcome: Their strengths match the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's aspect.</param>
    public void Follow(CameraPose pose, double aspect)
    {
        Weather.Follow(pose, aspect);
        _lights?.Follow(pose, aspect);
        _smoke?.Follow(pose, aspect);
        _hints.Glow(Chrome.MotionSetting.Reduced);
        _miniature?.Follow(pose.Tilt);
    }

    /// <summary>The terrain view of the scene.</summary>
    /// <remarks>
    /// <para>Purpose: The map view scrolls its columns with the camera.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TerrainView Terrain => _terrain;

    /// <summary>The weather drawn on this map, mild until it is shown.</summary>
    public MapWeather Weather { get; private set; } = null!;

    /// <summary>The drawn ground at the current relief.</summary>
    /// <remarks>
    /// <para>Purpose: Frame sizes for the camera and ground heights.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DrawnGround Ground => _terrain.Ground!;

    /// <summary>The cells of the scene's surface.</summary>
    /// <remarks>
    /// <para>Purpose: Lets callers test that a cell is on the map.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The surface's cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableArray<HexCell> Cells => _content.Ground.Surface.Cells;

    /// <summary>The look of the ground off the map.</summary>
    private static CellLook OffMap => new() { Ground = TerrainPalette.OffMap, Side = default, HasBorder = false, Explored = true, Selected = false };

    /// <summary>Builds the nodes.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain, the look textures and the layers.</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: The ground and its layers are under this node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content from the worker.</param>
    public void Build(SceneContent content)
    {
        foreach (Action step in BuildSteps(content))
        {
            step();
        }
    }

    /// <summary>Gives the steps of <see cref="Build"/>, in order, so a caller can draw a frame between them.</summary>
    /// <remarks>
    /// <para>Purpose: The global map's terrain takes most of a second to build. The preview behind the splash runs one step a frame, so the splash
    /// bar keeps moving. The inside of one upload or mesh build is never split.</para>
    /// <para>When to use: Run every step, once and in order, on the main thread. The scene must not be shown before the last one has run.</para>
    /// <para>Expected outcome: The ground's textures, then its meshes, then its looks and layers. A palette or effect change that arrives between
    /// steps is applied by the last one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content from the worker.</param>
    /// <returns>The steps.</returns>
    public IReadOnlyList<Action> BuildSteps(SceneContent content) =>
    [
        () =>
        {
            _content = content;
            _terrain = new TerrainView { Name = "Terrain" };
            AddChild(_terrain);
            _terrain.BuildMaterial(content.Images, content.Ground);
        },
        () => _terrain.BuildChunks(),
        () => FinishBuild(content),
    ];

    /// <summary>Adds the looks and layers to the built ground.</summary>
    /// <remarks>
    /// <para>Purpose: The last step of <see cref="BuildSteps"/>.</para>
    /// <para>When to use: After the ground's meshes exist.</para>
    /// <para>Expected outcome: The scene is complete, and <see cref="Repaint"/> and <see cref="ApplySwitches"/> work from here on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content from the worker.</param>
    private void FinishBuild(SceneContent content)
    {
        _terrain.ShowCoastline(!content.Battle);
        _miniature = new MiniatureBlur();
        AddChild(_miniature);
        _layers.AddSwitched(_miniature);
        _picker = new SurfacePicker(content.Ground.Surface);
        var looks = content.Looks(null);
        _looks = new CellLookLayer(_terrain.Material!, CellLookTable.EncodeColors(looks, OffMap), CellLookTable.EncodeFlags(looks));
        _glow = new BorderGlowLayer(_terrain);
        _layers.AddSwitched(_glow);
        Weather = new MapWeather(_terrain) { Name = "Weather" };
        AddChild(Weather);
        AddLayer(Weather);
        if (content.Merged is not null)
        {
            _hints.UseMergingShaders();
        }

        _hints.Build(_terrain, content.Hints, UnexploredIn(looks));
        AddLayer(_hints);
        _layers.AddSwitched(new DimmingLayer(_terrain, _hints.Materials));
        if (!content.Streets.IsDefaultOrEmpty)
        {
            _streets = new StreetLayer(_terrain, content.Streets);
            _streets.Build(UnexploredIn(looks));
            AddLayer(_streets);
        }

        if ((content.Urban is not null || content.Battle) && !LookSwitches.LaunchedOff(LookEffect.Blocks))
        {
            _lights = new CityLightLayer(_terrain, content.Battle ? HintKinds.BattleBlockScale : 1.0);
            AddLayer(_lights);
        }

        if (content.Proof is null && !LookSwitches.LaunchedOff(LookEffect.Smoke))
        {
            _smoke = new SmokeLayer(_terrain, content.Battle ? SmokeLook.BattleScale : 1.0);
            AddLayer(_smoke);
        }

        if (content.Merged is { } merged)
        {
            _cities = new CityStepView(merged, _hints, (_streets, _lights, _smoke));
        }

        _fronts = new FrontLineLayer(_terrain);
        AddLayer(_fronts);

        if (content.Proof is ProofContent proof)
        {
            var layer = new ProofLayer(_terrain, proof) { Name = "Proof" };
            _proofLayer = layer;
            AddChild(layer);
            AddLayer(layer);
        }

        _built = true;
        if (_repaintWanted)
        {
            Repaint();
        }

        if (_switchesWanted)
        {
            ApplySwitches();
        }
    }

    /// <summary>The miniature look's blur, set once the scene is built.</summary>
    private MiniatureBlur? _miniature;

    /// <summary>The streets of the urban cells, or null for a scene with none.</summary>
    private StreetLayer? _streets;

    /// <summary>The clearance lights, or null for a scene with none.</summary>
    private CityLightLayer? _lights;

    /// <summary>The smoke over rubble, or null for a scene with none.</summary>
    private SmokeLayer? _smoke;

    /// <summary>The smoke over rubble, or null for a scene with none.</summary>
    public SmokeLayer? Smoke => _smoke;

    /// <summary>The merged city of a strategic map, or null for a battle, the map proof and a map drawn without blocks.</summary>
    private CityStepView? _cities;

    /// <summary>Shows the merge step that belongs to the view.</summary>
    /// <remarks>
    /// <para>Purpose: Neighboring blocks are drawn as one as the view pulls back.</para>
    /// <para>When to use: Each frame that a match's map is shown. A scene without a merged city ignores it, as every scene does before its first board.</para>
    /// <para>Expected outcome: The blocks, rubble and street lines of the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="viewportHeight">The height of the view in pixels.</param>
    public void FollowCities(CameraPose pose, double viewportHeight) => _cities?.Follow(pose, viewportHeight);

    /// <summary>The front lines, set once the scene is built.</summary>
    private FrontLineLayer? _fronts;

    /// <summary>Lights the edges where the board's opposing units stand face to face.</summary>
    /// <param name="board">The board of the map or battle.</param>
    public void ShowFronts(IUnitBoard board) => _fronts?.Show(board);

    /// <summary>Whether the last step of the build has run.</summary>
    private bool _built;

    /// <summary>Whether the palette changed while the scene was being built.</summary>
    private bool _repaintWanted;

    /// <summary>Whether an effect row changed while the scene was being built.</summary>
    private bool _switchesWanted;

    /// <summary>Adds a layer that follows the relief.</summary>
    /// <remarks>
    /// <para>Purpose: A match adds its units and marks this way.</para>
    /// <para>When to use: After <see cref="Build"/>, on the main thread.</para>
    /// <para>Expected outcome: The layer is refreshed with every relief change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The layer.</param>
    public void AddLayer(IGroundLayer layer) => _layers.Add(layer);

    /// <summary>Colors the scene again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A palette change recolors the terrain, the sea, the lines, the hints and the names without loading the map's data again. The owner then applies its cell looks again, because the ground colors are in them.</para>
    /// <para>When to use: On the main thread, after <see cref="MapPaletteChoice.Changed"/>.</para>
    /// <para>Expected outcome: Every part that reads the palette holds the new colors. Nothing happens before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Repaint()
    {
        if (!_built)
        {
            _repaintWanted = true;
            return;
        }

        _repaintWanted = false;
        _terrain.Repaint();
        _looks.Repaint();
        _layers.Repaint();
        NotifyOwner();
    }

    /// <summary>Follows the MAP EFFECTS rows again.</summary>
    /// <remarks>
    /// <para>Purpose: A row changed, so the terrain, the hints and each layer show or hide their effect without loading the map's data again.</para>
    /// <para>When to use: On the main thread, after <see cref="LookSwitches.Changed"/>.</para>
    /// <para>Expected outcome: Every effect matches <see cref="LookSwitches"/>. Nothing happens before <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        if (!_built)
        {
            _switchesWanted = true;
            return;
        }

        _switchesWanted = false;
        _terrain.ApplySwitches();
        _layers.ApplySwitches();
        NotifyOwner();
    }

    /// <summary>Lets the owner apply its looks and bands again, or applies the content's own looks.</summary>
    private void NotifyOwner()
    {
        if (Repainted is { } owner)
        {
            owner();
        }
        else
        {
            ApplyLooks(_content.Looks(Selected));
        }
    }

    /// <summary>Raised after a palette change recolored the scene, so the owner can apply its own looks again.</summary>
    /// <remarks>
    /// <para>Purpose: The ground colors are in the cell looks, which the owner builds from its board. Without a subscriber the scene applies the looks of its own content.</para>
    /// <para>When to use: The owner of a match, a battle or a preview subscribes after <see cref="Build"/>.</para>
    /// <para>Expected outcome: Raised on the main thread from <see cref="Repaint"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Repainted;

    /// <summary>Listens for palette changes while the scene is in the tree.</summary>
    private PaletteWatch? _watch;

    /// <summary>Starts listening for palette changes.</summary>
    /// <remarks>
    /// <para>Purpose: Every scene, in a match, a battle, a replay or a preview, recolors at once when the palette changes.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The scene repaints on each change of the palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _EnterTree() => _watch ??= new PaletteWatch(Name, Repaint, ApplySwitches);

    /// <summary>Stops listening for palette changes.</summary>
    /// <remarks>
    /// <para>Purpose: A scene that left the tree must not be repainted.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No repaint afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _watch?.Dispose();
        _watch = null;
    }

    /// <summary>Replaces the colors and flags of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: Territory and the explored hexes change during a match.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: The shader shows the new looks in the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="looks">One look for each surface cell, in surface order.</param>
    public void ApplyLooks(IReadOnlyList<CellLook> looks)
    {
        HashSet<HexCell> unexplored = UnexploredIn(looks);
        _hints.Hide(unexplored);
        _streets?.Hide(unexplored);
        _looks.Update(CellLookTable.EncodeColors(looks, OffMap), CellLookTable.EncodeFlags(looks));
    }

    /// <summary>Lets each known side's color glow along the edges of its territory.</summary>
    /// <param name="board">The board.</param>
    public void ShowGlow(MapBoard board) => _glow.Show(board);

    /// <summary>Turns the sample pieces of a map proof to the camera.</summary>
    /// <param name="pose">The camera's pose.</param>
    public void TurnSamples(CameraPose pose) => _proofLayer?.Update(pose.RotationDegrees);

    /// <summary>Shows the hint kinds that belong to a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: Grass, reeds and rocks show only at the nearer views.</para>
    /// <para>When to use: Each frame, with the camera's distance.</para>
    /// <para>Expected outcome: Only a kind whose answer changed is touched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cameraDistance">The camera's distance from its target.</param>
    public void ShowHintsFor(double cameraDistance) => _hints.ShowFor(cameraDistance);

    /// <summary>The last board's urban blocks, which finds the hexes that changed.</summary>
    private readonly UrbanBlockChanges _blocks = new();

    /// <summary>Shows urban blocks that the caller placed.</summary>
    /// <remarks>
    /// <para>Purpose: A battle places its blocks and rubble by cell, with no board. A cell with nothing loses what it showed.</para>
    /// <para>When to use: When a battle opens and when a view changes a cell.</para>
    /// <para>Expected outcome: The blocks of the cells are drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="blocks">The blocks and rubble by cell.</param>
    /// <param name="widthScale">How much wider than a world-map block these are.</param>
    public void ShowBlocks(IReadOnlyDictionary<HexCell, UrbanBlocks> blocks, double widthScale = 1.0) => _hints.ShowBlocks(blocks, widthScale);

    /// <summary>Shows the urban blocks of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Stands a block on each standing urban cell of the explored hexes, and rebuilds only the chunks of hexes that changed.</para>
    /// <para>When to use: When a match's board arrives. It does nothing for a map without urban spots.</para>
    /// <para>Expected outcome: The hint layer shows the board's blocks and rubble, and the cells that carry a piece of rubble come back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public IReadOnlySet<HexCell> ShowBlocks(MapBoard board)
    {
        if (_content?.Urban is UrbanSpots spots)
        {
            IReadOnlyDictionary<HexCell, UrbanBlocks> changed = _blocks.Next(board, spots);
            _hints.ShowBlocks(changed);
            _cities?.ShowBlocks(changed.Keys, _blocks);
            _lights?.Show(
            [
                .. board.Marks.Where(marks => spots.Has(marks.Cell) && board.IsExplored(marks.Cell))
                    .SelectMany(marks => spots.Lights(marks.Cell, marks.Start.UrbanCells - marks.Now.UrbanCells).Select(light => (light, CityLightLook.ColorFor(board.ControllerOf(marks.Cell))))),
            ]);
            _cities?.ShowLightsAndSmoke(board, spots, _content.Ground.Surface);
        }

        _smoke?.Show(SmokeSources.ForBoard(board, _content?.Urban, _content!.Ground.Surface));
        return _blocks.PieceCells;
    }

    /// <summary>Lists the hexes that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: A tree on an unexplored hex would tell its terrain.</para>
    /// <para>When to use: When the looks change, for the tree layer.</para>
    /// <para>Expected outcome: The cells whose look is unexplored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="looks">One look for each surface cell, in surface order.</param>
    private HashSet<HexCell> UnexploredIn(IReadOnlyList<CellLook> looks) =>
        [.. _content.Ground.Surface.Cells.Where((_, index) => index < looks.Count && !looks[index].Explored)];

    /// <summary>Sets the color of the selected hex's outline.</summary>
    /// <remarks>
    /// <para>Purpose: The outline takes the viewing seat's map color.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The shader draws the outline in this color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    public void SetSelectionColor(Color color) => _terrain.Material!.SetShaderParameter("selection_color", new Vector3(color.R, color.G, color.B));

    /// <summary>Finds the cell under a ray.</summary>
    /// <remarks>
    /// <para>Purpose: Casts the ray through the picker, which accepts any X on a wrapping map.</para>
    /// <para>When to use: On a click.</para>
    /// <para>Expected outcome: The cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ray">The ray in world space.</param>
    public HexCell? PickAt(GroundRayStart ray) => _picker.CellAt(_terrain.Ground!, ray);

    /// <summary>Gives how far along a ray the ground is.</summary>
    /// <remarks>
    /// <para>Purpose: A build panel behind a ridge must not take a press on the ridge in front of it.</para>
    /// <para>When to use: When a press is tested against the panels.</para>
    /// <para>Expected outcome: The distance to the first ground hit, or null when the ray misses the ground or no ground is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ray">The ray in world space.</param>
    /// <returns>The distance along the ray's unit direction, or null.</returns>
    public double? GroundDistance(GroundRayStart ray) => _terrain.Ground is { } ground ? GroundRay.Cast(ground, ray)?.Distance : null;

    /// <summary>The selected cell.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the panel open a battle on it. A cell of the strategic map is a strategic hex, and of a battle a tactical cell.</para>
    /// <para>When to use: After <see cref="Select"/>.</para>
    /// <para>Expected outcome: Null when nothing is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Selected { get; private set; }

    /// <summary>Selects a cell or clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Updates only the flags texture.</para>
    /// <para>When to use: On a click or an option.</para>
    /// <para>Expected outcome: The description of the cell, or an empty string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell, or null to clear.</param>
    public string Select(HexCell? cell)
    {
        Selected = cell;
        _looks.UpdateFlags(CellLookTable.EncodeFlags(_content.Looks(cell)));
        return cell is HexCell chosen ? _content.Describe(chosen) : string.Empty;
    }

    /// <summary>Changes the relief setting.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the terrain's height scale and then every layer that stands on the ground.</para>
    /// <para>When to use: When the player picks another setting.</para>
    /// <para>Expected outcome: Everything follows the new height in the same frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setting">The relief setting.</param>
    public void SetRelief(ReliefExaggeration setting) =>
        SetExaggeration(ExaggerationTable.Factor(setting, _content.StrategicResolution, _content.Battle));

    /// <summary>Changes the relief factor directly.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the panel's slider try any number from 1 to 60.</para>
    /// <para>When to use: When the player moves the slider.</para>
    /// <para>Expected outcome: Everything follows the new height in the same frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exaggeration">The factor.</param>
    public void SetExaggeration(double exaggeration)
    {
        _terrain.SetExaggeration(exaggeration);
        _layers.Refresh(_terrain.Ground!);
    }
}
