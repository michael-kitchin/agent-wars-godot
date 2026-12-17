using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Godot.Terrain;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The terrain, the camera and the layers of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds what a match draws on the map: the sun, the camera rig, the shared terrain scene with its picking, and the unit and mark layers. It knows a <see cref="MapBoard"/> and nothing about the host.</para>
/// <para>When to use: The game client adds one when a match's map has loaded, and calls <see cref="Show"/> with the board of each view.</para>
/// <para>Expected outcome: The board's territory, fog, units and marks are drawn, and a click picks a hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchMap : Node3D, IPlaybackMap
{
    /// <summary>The look bands of the lights.</summary>
    private LookBands _bands = null!;

    /// <summary>The camera rig.</summary>
    private CameraRig _rig = null!;

    /// <summary>The shared terrain scene.</summary>
    private MapScene _scene = null!;

    /// <summary>The unit layer.</summary>
    private UnitLayer _units = null!;

    /// <summary>The mark layer.</summary>
    private MarkLayer _marks = null!;

    /// <summary>The board last shown, or null before the first view.</summary>
    private MapBoard? _board;

    /// <summary>The view name that the opening frame uses.</summary>
    private string _view = "start";

    /// <summary>The camera's starting rotation in degrees, kept so that framing the first view does not lose it.</summary>
    private double _turn;

    /// <summary>The layer that draws order lines.</summary>
    private OrderLayer _orders = null!;

    /// <summary>The layer that draws airports, seaports and cities.</summary>
    private InfraLayer _infra = null!;

    /// <summary>Follows the camera and says what the map shows at its distance.</summary>
    private DetailTracker _detail = null!;

    /// <summary>The borders, roads, railways and names that lie over the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The one thing that the match map knows of them. It reads its packs on a worker and shows what the zoom allows.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The match's one set of details.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapDetails _details = null!;

    /// <summary>The layer that draws the lines and marks of a playback.</summary>
    private PlaybackLayer _playback = null!;

    /// <summary>The coins lost in a playback.</summary>
    private WreckLayer _wrecks = null!;

    /// <summary>The sight lines of a recorded turn.</summary>
    private SightLayer _sights = null!;

    /// <summary>The input that turns clicks into a selection.</summary>
    private MapInput _input = null!;

    /// <summary>The inspection layer, which a battle hides with the scene.</summary>
    private InspectionLayer _inspectionLayer = null!;

    /// <summary>Whether a battle covers the map.</summary>
    private bool _covered;

    /// <summary>Tells whether a board has been drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for the first view to be drawn.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: True after the first <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _board is not null;

    /// <summary>The map's inspection layers.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sets the layers that the minimap's tabs chose, and the client gives it each view.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The match's one inspection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapInspection Inspection { get; private set; } = null!;

    /// <summary>The input that holds the selection.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome listens to it and changes the selection through it.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The match's one map input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapInput Input => _input;

    /// <summary>The layer that draws the lines of orders.</summary>
    /// <remarks>
    /// <para>Purpose: The order input shows its lines and the reach outline through it.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The match's one order layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderLayer Orders => _orders;

    /// <summary>The look bands of the map.</summary>
    /// <remarks>
    /// <para>Purpose: A battle scene shares them, so that its glint, haze and waves follow the same lights.</para>
    /// <para>When to use: When a battle scene is built.</para>
    /// <para>Expected outcome: The bands, after <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LookBands Bands => _bands;

    /// <summary>Covers the map with a battle, or uncovers it.</summary>
    /// <remarks>
    /// <para>Purpose: While a battle shows, the map keeps its state and its camera but draws nothing and takes no input. The node itself stays visible, because the lights are its children. A disabled node gets no input either. Its details leave the loading group, so that a screenshot of a battle does not wait for them. Uncovering makes the map's camera the current one again.</para>
    /// <para>When to use: When a battle opens and when it closes.</para>
    /// <para>Expected outcome: Covered: nothing of the map shows or runs. Uncovered: as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="covered">Whether a battle covers the map.</param>
    public void SetCovered(bool covered)
    {
        if (_scene is null || covered == _covered)
        {
            return;
        }

        _covered = covered;
        _scene.Visible = !covered;
        _inspectionLayer.Visible = !covered;
        ProcessModeEnum mode = covered ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        _scene.ProcessMode = mode;
        _rig.ProcessMode = mode;
        _input.ProcessMode = mode;
        _details.ProcessMode = mode;
        if (covered)
        {
            _details.Release();
        }
        else
        {
            _rig.GetNode<Camera3D>("Camera").MakeCurrent();
        }
    }

    /// <summary>Builds the scene from loaded content.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the light, the camera, the terrain, and the layers, and points the camera.</para>
    /// <para>When to use: Once, on the main thread, after the load.</para>
    /// <para>Expected outcome: The terrain is drawn with the looks of bare terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content that the worker made.</param>
    /// <param name="view">The camera's view name.</param>
    /// <param name="turn">The camera's rotation in degrees.</param>
    public void Build(SceneContent content, string view, double turn)
    {
        _turn = turn;
        _bands = new LookBands(MapLighting.AddTo(this));
        _rig = new CameraRig { Name = "CameraRig" };
        AddChild(_rig);
        _scene = new MapScene { Name = "Strategic" };
        AddChild(_scene);
        _scene.Build(content);
        _units = new UnitLayer(_scene.Terrain);
        _marks = new MarkLayer(_scene.Terrain);
        _scene.AddLayer(_units);
        _scene.AddLayer(_marks);
        _infra = new InfraLayer(_scene.Terrain);
        _scene.AddLayer(_infra);
        _detail = new DetailTracker(_scene.Ground.Surface.Frame, _scene.Cells);
        _details = MapDetails.AddTo(this, _scene, content.Details);
        _orders = new OrderLayer(_scene.Terrain);
        _scene.AddLayer(_orders);
        _playback = new PlaybackLayer(_scene.Terrain);
        _scene.AddLayer(_playback);
        _wrecks = new WreckLayer(_scene.Terrain, _units.Kit, () => _units.SymbolsRaised);
        _sights = new SightLayer(_scene.Terrain);
        _scene.AddLayer(_sights);
        var inspection = new InspectionLayer(_scene.Terrain) { Name = "Inspection", Reserved = _details.SetReserved };
        AddChild(inspection);
        _inspectionLayer = inspection;
        _scene.AddLayer(inspection);
        Inspection = new MapInspection(inspection, _details.SetCityNamesShown);
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, view, (0.0, 0.0), turn);
        _view = string.Equals(view, "wide", StringComparison.Ordinal) ? "start" : view;
        _input = new MapInput(_rig, _scene, _units) { Name = "MapInput" };
        AddChild(_input);
        _input.Changed += OnSelectionChanged;
    }

    /// <summary>Stops listening to the camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may call into a map that has left the tree.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No click reaches this map afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (_input is not null)
        {
            _input.Changed -= OnSelectionChanged;
        }

        _sights?.Dispose();
    }

    /// <summary>Keeps the ground columns under the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Scrolls the terrain across the 180th meridian and sets the shadow distance.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The map follows the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_scene is null || _covered)
        {
            return;
        }

        FollowConsole();
        if (Inspection.Follow(_rig.GetViewport(), _board, _rig.Pose, _rig.Aspect))
        {
            ApplyLooks();
        }

        _sights.Poll();
        _scene.Terrain.PlaceColumns(_scene.Ground.Surface.Frame.Wraps ? CameraFootprint.MiddleX(_rig.Pose, _rig.Aspect) : 0.0);
        _bands.Update(_rig.Pose, _rig.Aspect, _scene.Ground.Surface.Frame, _scene.Terrain);
        _scene.ShowHintsFor(_rig.Pose.Distance);
        _scene.Terrain.SetPixelWorld(UnitsPerPixel(Math.Max(1.0, _rig.GetViewport().GetVisibleRect().Size.Y)));
        _units.Face(_rig.Pose.RotationDegrees);
        _units.Tick(delta);
        _units.SetScreenScale(_rig.Pose.Distance, Math.Max(1.0, _rig.GetViewport().GetVisibleRect().Size.Y));
        _detail.Update(_rig.Pose, _rig.Aspect);
        _scene.Terrain.SetRippleStrength(_detail.RippleStrength);
        _infra.SetClose(_detail.Level.IsDetail);
        _details.Update(_detail.Level, _rig.Pose, _rig.Aspect);
    }

    /// <summary>Makes the coins' nodes and materials before the first view.</summary>
    /// <remarks>
    /// <para>Purpose: The first view's nodes and materials cost about 200 ms, which the loading screen can hide.</para>
    /// <para>When to use: Once, after the map is built, by the screen that the loading screen still covers (a played match or a recording).</para>
    /// <para>Expected outcome: The unit and wreck layers hold hidden nodes and cached materials for Neutral and every seat up to <paramref name="sides"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The most sides the match may have, such as the map's maximum.</param>
    public void WarmUp(int sides)
    {
        List<RgbColor> colors = [SeatPalettes.Of(AgentWars.Core.State.Owner.Neutral).Map];
        for (int seat = 1; seat <= sides; seat++)
        {
            colors.Add(SeatPalettes.Of(AgentWars.Core.State.Owner.Of(new AgentWars.Core.Seats.SeatId(seat))).Map);
        }

        _units.WarmUp(colors, WarmPool.Stacks(null));
        _wrecks.WarmUp();
    }

    /// <summary>Draws a board.</summary>
    /// <remarks>
    /// <para>Purpose: Updates the cell colors and flags, the coins and the marks, and frames the first view.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The map shows the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="look">The hex that the <c>look</c> option names, used for the first view.</param>
    public void Show(MapBoard board, HexCell? look)
    {
        bool first = _board is null;
        _board = board;
        _units.Show(board);
        _input.SetBoard(board);
        ApplyLooks();
        _marks.Show(board);
        _infra.Show(board);
        _scene.ShowBlocks(board);
        _details.SetExplored(board.IsExplored);
        if (first)
        {
            Frame(board, look);
        }
    }

    /// <summary>Draws one moment of a playback over the board that it started from.</summary>
    /// <remarks>
    /// <para>Purpose: The coins, lines and marks of the moment replace the board's own coins.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The map shows the moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board that the playback started from.</param>
    /// <param name="moment">The moment.</param>
    public void ShowMoment(IUnitBoard before, PlaybackMoment moment)
    {
        _units.ShowMoment(before, moment);
        _playback.Show(moment);
        _wrecks.Show(before, moment.Wrecks, _rig.Pose.RotationDegrees);
        _sights.Show(moment.SightMs);
    }

    /// <summary>Tells whether an owner's symbols are drawn mirrored.</summary>
    /// <remarks>
    /// <para>Purpose: The dice chips' mini tokens face the way the coins do.</para>
    /// <para>When to use: When a chip token is drawn.</para>
    /// <para>Expected outcome: The board's answer, or true for AI seats and Neutral before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public bool IsMirrored(AgentWars.Core.State.Owner owner) => _board?.IsMirrored(owner) ?? owner.Seat is null;

    /// <summary>Gives how far the picture is moved left, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Half the console's width, so the map keeps its middle in the part of the window that the console does not cover.</para>
    /// <para>When to use: Set once by the client.</para>
    /// <para>Expected outcome: Read each frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<float>? ViewShift { get; set; }

    /// <summary>The shift of the picture that the camera's target has been moved for.</summary>
    private float _shiftedPixels;

    /// <summary>Moves the camera's target when the console opens or folds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's map container shrinks when the console opens, so what was in the middle of the window is in the middle of the part that stays visible. The target moves sideways by half the change of the console's width, as the picture is a ground pan.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The target follows <see cref="ViewShift"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FollowConsole()
    {
        float shift = ViewShift?.Invoke() ?? 0f;
        if (Math.Abs(shift - _shiftedPixels) < 0.5f || _rig.Pose.Distance <= 0.0)
        {
            return;
        }

        double unitsPerPixel = UnitsPerPixel(Math.Max(1.0, _rig.GetViewport().GetVisibleRect().Size.Y));
        (double x, double z) = CameraPose.Rotate((shift - _shiftedPixels) * unitsPerPixel, 0.0, _rig.Pose.RotationDegrees);
        _rig.Nudge(x, z);
        _shiftedPixels = shift;
    }

    /// <summary>Gives the world units that one pixel covers at the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: The borders, the pan that follows the console and the scale bar all turn pixels into ground.</para>
    /// <para>When to use: After the camera has a pose.</para>
    /// <para>Expected outcome: World units per pixel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewportHeight">The window's height in pixels, above zero.</param>
    private double UnitsPerPixel(double viewportHeight) => 2.0 * _rig.Pose.Distance * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0) / viewportHeight;

    /// <summary>Gives the ground distance that one pixel covers at the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: The scale bar's input. The camera's vertical field of view spans the window's height at the target's distance.</para>
    /// <para>When to use: Each frame, by the scale bar.</para>
    /// <para>Expected outcome: Meters per pixel, or 0 before the window has a height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewportHeight">The window's height in pixels.</param>
    public double MetersPerPixel(double viewportHeight)
    {
        if (viewportHeight <= 0.0)
        {
            return 0.0;
        }

        return UnitsPerPixel(viewportHeight) / _scene.Ground.Surface.Frame.UnitsPerMeter;
    }

    /// <summary>Gives the corners of what the camera shows, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The minimap draws the outline.</para>
    /// <para>When to use: Each frame, by the minimap.</para>
    /// <para>Expected outcome: Four corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableArray<(double X, double Z)> Footprint() => CameraFootprint.Corners(_rig.Pose, _rig.Aspect);

    /// <summary>The map's surface.</summary>
    /// <remarks>
    /// <para>Purpose: The minimap paints from it.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapSurface Surface => _scene.Ground.Surface;

    /// <summary>Changes the relief and refits every layer.</summary>
    /// <remarks>
    /// <para>Purpose: The Settings dialog applies at once to the terrain, coins, marks and lines.</para>
    /// <para>When to use: When the player picks a value.</para>
    /// <para>Expected outcome: Everything follows the new height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The choice.</param>
    public void SetRelief(ReliefExaggeration relief) => _scene.SetRelief(relief);

    /// <summary>Removes the lines and marks of a playback.</summary>
    /// <remarks>
    /// <para>Purpose: The new view is drawn right after.</para>
    /// <para>When to use: When a playback ends.</para>
    /// <para>Expected outcome: The playback layer is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndPlayback()
    {
        _playback.Clear();
        _wrecks.Clear();
        _sights.Clear();
    }

    /// <summary>Gives the lines and marks of a playback to the map before it plays.</summary>
    /// <remarks>
    /// <para>Purpose: They are built a few in each frame, so no stage starts with a stutter.</para>
    /// <para>When to use: Once, when a playback starts.</para>
    /// <para>Expected outcome: Nothing shows yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The script of the playback.</param>
    public void PreparePlayback(PlaybackScript script) => _playback.Prepare(script.Lines, script.Marks);

    /// <summary>Starts to make the geometry of a recorded turn's sight lines.</summary>
    /// <remarks>
    /// <para>Purpose: The work runs on a worker while the turn is held, so the sight stage has its lines when it starts.</para>
    /// <para>When to use: When a turn with sight lines is loaded or its animation starts.</para>
    /// <para>Expected outcome: The lines show in the sight stage of the moments that follow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    public void PrepareSights(AgentWars.Presentation.Playback.SightLines lines) => _sights.Prepare(lines);

    /// <summary>Gives where a hex is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Build markers follow their hex. The point is on the copy of the terrain that is nearest the camera.</para>
    /// <para>When to use: Each frame that a marker shows.</para>
    /// <para>Expected outcome: A viewport position, or null when the hex is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public Vector2? ScreenOf(HexCell cell)
    {
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = _scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        var local = new Vector3((float)at.X, (float)_scene.Ground.HeightAt(at.X, at.Z), (float)at.Z);
        return _rig.ScreenOf(column.ToGlobal(local));
    }

    /// <summary>Gives where the lower rim of a hex's coin is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips hang just below the stack they belong to. A coin rises on a stem, so the hex's center on the ground is not under it on the screen. The coin's height and size come from the coin code.</para>
    /// <para>When to use: Each frame that a chip shows.</para>
    /// <para>Expected outcome: A viewport position, or null when the coin is behind the camera. The point is the same whether or not the hex holds a coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public Vector2? CoinBottomOf(HexCell cell)
    {
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = _scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        var middle = new Vector3((float)at.X, (float)TokenStem.MiddleHeight(_scene.Ground, at.X, at.Z), (float)at.Z);
        return _rig.ScreenOf(column.ToGlobal(middle) - (_rig.Up * (float)TokenStem.DrawnRadius));
    }

    /// <summary>The camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement moves it.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CameraRig Rig => _rig;

    /// <summary>Moves the camera to a named test place.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement puts the camera at its wide, middle, close and closest views.</para>
    /// <para>When to use: At the start of each measured view.</para>
    /// <para>Expected outcome: The camera moves. An unknown name does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The place: steep, steep-closest, flat, meridian, middle or widest.</param>
    /// <param name="map">The match's map.</param>
    public void Place(string command, GameMap map)
    {
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        if (TestPlaces.Of(command, map, frame) is ({ } view, var target))
        {
            _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, view, target, 0.0);
        }
    }

    /// <summary>Moves the camera to the middle of the units that are on the board.</summary>
    /// <remarks>
    /// <para>Purpose: An observer with the next turn on automatic is framed on the action once for each turn, as the reference fits the box around the units: padded by three hexes, within the camera's zoom limits.</para>
    /// <para>When to use: When a turn's view is shown and <see cref="MapFraming.ShouldAutoFrame"/> says so.</para>
    /// <para>Expected outcome: The camera targets the center of the box around the visible units and stands far enough to show it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void FrameUnits(MapBoard board) => Fit([.. board.Piles.Select(pile => pile.Cell)], false);

    /// <summary>Glides the camera to one hex, keeping its zoom.</summary>
    /// <remarks>
    /// <para>Purpose: A row of the Build or Forces tab brings its hex into view. The glide takes the shortest way around a map that wraps, and the console's shift is reset so the hex ends in the middle of the part of the map that the console does not cover.</para>
    /// <para>When to use: When a tab row is pressed.</para>
    /// <para>Expected outcome: The camera targets the hex at its present distance. Nothing happens when the hex is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public void FocusOn(HexCell cell) => Fit([cell], true);

    /// <summary>Glides the camera toward one hex and zooms to fit it.</summary>
    /// <remarks>
    /// <para>Purpose: The zoom of a battle's opening: the camera goes to the hex while the battle scene loads.</para>
    /// <para>When to use: When a battle is about to open.</para>
    /// <para>Expected outcome: The camera targets the hex and stands as near as the hex's fit allows. Nothing happens when the hex is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public void GlideToward(HexCell cell) => Fit([cell], false);

    /// <summary>Fits the camera to some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that frames hexes for the three methods above.</para>
    /// <para>When to use: By those methods.</para>
    /// <para>Expected outcome: The camera glides, and the console's shift starts again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes.</param>
    /// <param name="keepZoom">Whether the camera keeps its distance.</param>
    private void Fit(ImmutableArray<HexCell> cells, bool keepZoom)
    {
        if (MatchMapFraming.Fit(_rig, _scene.Ground.Surface.Frame, cells, keepZoom))
        {
            _shiftedPixels = 0f;
        }
    }

    /// <summary>Points the camera at the seat's opening units, or at a named hex.</summary>
    /// <remarks>
    /// <para>Purpose: The map opens near the seat's own units. A named hex wins.</para>
    /// <para>When to use: Once, with the first view.</para>
    /// <para>Expected outcome: The camera targets a hex that the seat knows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="look">The named hex, or null.</param>
    private void Frame(MapBoard board, HexCell? look)
    {
        System.Collections.Immutable.ImmutableArray<HexCell> focus = MapFraming.OpeningFocus(board);
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        WorldPoint point;
        if (look is HexCell named)
        {
            point = frame.WorldAt(HexGrid.Center(named));
        }
        else if (!focus.IsDefaultOrEmpty && MapFraming.MeanOf(focus) is { } mean)
        {
            // The reference centers the mean of the player's opening units, which lie in the home region.
            point = frame.WorldAt(mean);
        }
        else
        {
            return;
        }

        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _view, (point.X, point.Z), _turn);
        _shiftedPixels = 0f;
    }

    /// <summary>Uploads the looks of every cell for the current board and selection.</summary>
    /// <remarks>
    /// <para>Purpose: Territory, fog and selection are in the two small textures.</para>
    /// <para>When to use: After a view and after a click.</para>
    /// <para>Expected outcome: The shader shows the looks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyLooks()
    {
        if (_board is null)
        {
            return;
        }

        var looks = new CellLook[_scene.Cells.Length];
        for (int index = 0; index < looks.Length; index++)
        {
            HexCell cell = _scene.Cells[index];
            looks[index] = Inspection.Look(_board.LookOf(cell, _input.SelectedHex == cell));
        }

        _scene.ApplyLooks(looks);
        if (_board.Viewer is { } viewer)
        {
            _scene.SetSelectionColor(Chrome.ChromeTheme.ToColor(SeatPalettes.Of(viewer).Map));
        }
    }

    /// <summary>Redraws the hex look and the rings after the selection changed.</summary>
    /// <remarks>
    /// <para>Purpose: The picked hex is in the cell textures and the rings are on the coin stacks.</para>
    /// <para>When to use: When the map input reports a change.</para>
    /// <para>Expected outcome: The map shows the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnSelectionChanged()
    {
        _units.ShowSelection(_input.SelectedCells());
        ApplyLooks();
    }
}
