using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The scene of one battle that a match plays.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="BattleView"/> on its own terrain with its own camera rig, and plays the script of a beat on it. It adds no light and no environment, because the world map's stay in the world and two environments in one world conflict, and it shares the world map's look bands. It has no input node, so a click does nothing.</para>
/// <para>When to use: Made by the battle host when a battle opens, and freed when it closes.</para>
/// <para>Expected outcome: The battle's ground, marks, infrastructure and coins, and the playback of each beat. It decides nothing: every row comes from <see cref="BattleGround"/> and <see cref="BattleUnitBoard"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleMap : Node3D, IPlaybackMap
{
    /// <summary>The look bands that the world map made.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the glint, materials, haze and waves from the camera, as the world map does.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private LookBands _bands = null!;

    /// <summary>The battle's own camera.</summary>
    /// <remarks>
    /// <para>Purpose: Views that arrive during a battle cannot move it.</para>
    /// <para>When to use: Each frame, and when the battle is framed.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraRig _rig = null!;

    /// <summary>The terrain and its layers.</summary>
    /// <remarks>
    /// <para>Purpose: The shared terrain scene.</para>
    /// <para>When to use: By every layer.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapScene _scene = null!;

    /// <summary>The coins of the sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the board.</para>
    /// <para>When to use: By <see cref="Show"/> and the playback.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private UnitLayer _units = null!;

    /// <summary>The fortification ticks.</summary>
    /// <remarks>
    /// <para>Purpose: Draws <see cref="BattleGround.Ticks"/>.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MarkLayer _marks = null!;

    /// <summary>The airports, seaports, rubble and city disks.</summary>
    /// <remarks>
    /// <para>Purpose: Draws <see cref="BattleGround.Infrastructure"/>.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private InfraLayer _infra = null!;

    /// <summary>Tracks the camera's zoom for the ripples and the detail.</summary>
    /// <remarks>
    /// <para>Purpose: The same tracker as the world map's.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private DetailTracker _detail = null!;

    /// <summary>The lines and names near the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Roads, railways, borders and city names, which appear when their packs are read.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapDetails _details = null!;

    /// <summary>The lines and marks of a beat's script.</summary>
    /// <remarks>
    /// <para>Purpose: Strikes, shots and marches.</para>
    /// <para>When to use: By <see cref="IPlaybackMap"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PlaybackLayer _playback = null!;

    /// <summary>The wrecks of lost coins.</summary>
    /// <remarks>
    /// <para>Purpose: Lost coins sink during a beat.</para>
    /// <para>When to use: By <see cref="IPlaybackMap"/>.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private WreckLayer _wrecks = null!;

    /// <summary>The cells that have a place name, which get a disk and no block.</summary>
    /// <remarks>
    /// <para>Purpose: Input of <see cref="BattleGround"/>.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The named cells of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlySet<HexCell> _named = new HashSet<HexCell>();

    /// <summary>The block spots on screen, by cell.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Show"/> send only what changed.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Empty before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableDictionary<HexCell, HintSpot> _blocks = ImmutableDictionary<HexCell, HintSpot>.Empty;

    /// <summary>The board on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which side the chips mirror.</para>
    /// <para>When to use: By <see cref="IsMirrored"/>.</para>
    /// <para>Expected outcome: Null before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BattleUnitBoard? _board;

    /// <summary>The battle view that is drawn now.</summary>
    /// <remarks>
    /// <para>Purpose: The T key redraws the terrain fill and the ticks of this view.</para>
    /// <para>When to use: Set by <see cref="Show"/>.</para>
    /// <para>Expected outcome: Null before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BattleView? _view;

    /// <summary>Whether the T key is held.</summary>
    /// <remarks>
    /// <para>Purpose: Holding T hides the terrain fill and the fortification ticks, as in the world map, so the units and the lines read clearly.</para>
    /// <para>When to use: Polled each frame.</para>
    /// <para>Expected outcome: True only while T is down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _held;

    /// <summary>The input of a battle that the player fights, or null while none is wanted.</summary>
    /// <remarks>
    /// <para>Purpose: Clicks on the battle's ground select units and give orders only for a party.</para>
    /// <para>When to use: Made by <see cref="EnableInput"/>.</para>
    /// <para>Expected outcome: Null for an observer's battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapInput? _input;

    /// <summary>The layer that draws the drafts, the reach ring and the hover route.</summary>
    /// <remarks>
    /// <para>Purpose: Orders are drawn on the battle's ground as on the world map.</para>
    /// <para>When to use: Fed by the battle's order input.</para>
    /// <para>Expected outcome: Always present once built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OrderLayer _orders = null!;

    /// <summary>Moves the camera's target with the console.</summary>
    /// <remarks>
    /// <para>Purpose: The same shift as the world map's, so that the battle stays centered in the free part of the window.</para>
    /// <para>When to use: Followed each frame, and its shift is reset when the camera is framed anew.</para>
    /// <para>Expected outcome: Set once the camera rig exists, never null after that.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ConsolePan _pan = null!;

    /// <summary>How far the console covers the window, in pixels, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Shifts the camera's target so that the battle stays centered in the free part of the window.</para>
    /// <para>When to use: Set by the host that shows the battle.</para>
    /// <para>Expected outcome: Read each frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<float>? ViewShift { get; set; }

    /// <summary>The battle's own camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host block its keys and apply the client's preferences.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CameraRig Rig => _rig;

    /// <summary>The piles of the battle's last view, or null before the first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the documentation pictures pick a unit and a cell by what the battle holds.</para>
    /// <para>When to use: Read once a view has been shown.</para>
    /// <para>Expected outcome: The board that <see cref="Show"/> was given last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleUnitBoard? Board => _board;

    /// <summary>The battle's last view, or null before the first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the documentation pictures find a cell by its terrain, road or railway.</para>
    /// <para>When to use: Read once a view has been shown.</para>
    /// <para>Expected outcome: The view that <see cref="Show"/> was given last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Core.Views.BattleView? View => _view;

    /// <summary>The battle's input, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the theater forward the events of the active map.</para>
    /// <para>When to use: Read by the theater and the order input.</para>
    /// <para>Expected outcome: Null until <see cref="EnableInput"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapInput? Input => _input;

    /// <summary>The layer of the drafts and the hover route.</summary>
    /// <remarks>
    /// <para>Purpose: The order input draws on it.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: Always present once built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderLayer Orders => _orders;

    /// <summary>Makes the battle's input the first time a client is a party.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's scene stays without input, and a party's scene gets the same gestures as the world map.</para>
    /// <para>When to use: When a shown view makes the client a party.</para>
    /// <para>Expected outcome: The input, enabled. A later call returns the same one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapInput EnableInput()
    {
        if (_input is null)
        {
            _input = new MapInput(_rig, _scene, _units) { Name = "BattleInput" };
            AddChild(_input);
            _input.Changed += () => _units.ShowSelection(_input.SelectedCells());
            if (_board is not null)
            {
                _input.SetBoard(_board);
            }
        }

        _input.Enabled = true;
        return _input;
    }

    /// <summary>Makes a pointer tracker over the battle's ground.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that the client only watches has no input, and its hex tip still needs the hex under the pointer.</para>
    /// <para>When to use: Once, by the watched battle's hex tips.</para>
    /// <para>Expected outcome: A tracker that picks hexes of this scene, and takes no clicks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapHover MakeHover() => new(_rig, _scene);

    /// <summary>Switches the battle's input off.</summary>
    /// <remarks>
    /// <para>Purpose: A later view may no longer make the client a party, so its selection and aim go.</para>
    /// <para>When to use: When a shown view does not make the client a party.</para>
    /// <para>Expected outcome: The input ignores clicks and holds no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void DisableInput()
    {
        if (_input is null)
        {
            return;
        }

        _input.Clear();
        _input.Enabled = false;
    }

    /// <summary>Makes the scene, its camera and its layers.</summary>
    /// <remarks>
    /// <para>Purpose: Builds everything that a battle draws, on the terrain that the loader made. The camera sees the whole area and cannot leave it.</para>
    /// <para>When to use: Once, when the load is done and the battle opens.</para>
    /// <para>Expected outcome: A scene ready for <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The loaded content.</param>
    /// <param name="bands">The look bands of the world map.</param>
    /// <param name="turn">The camera's rotation in degrees.</param>
    public void Build(SceneContent content, LookBands bands, double turn)
    {
        _bands = bands;
        _named = content.Details?.Map.CityNames.Keys.ToHashSet() ?? [];
        _rig = new CameraRig { Name = "CameraRig" };
        _pan = new ConsolePan(_rig);
        AddChild(_rig);
        _scene = new MapScene { Name = "Battle" };
        AddChild(_scene);
        _scene.Build(content);
        _scene.Repainted += () =>
        {
            _bands.Repaint();
            _wrecks.ApplySwitches();
            RepaintLooks();
        };
        _units = new UnitLayer(_scene.Terrain);
        _marks = new MarkLayer(_scene.Terrain);
        _scene.AddLayer(_units);
        _scene.AddLayer(_marks);
        _orders = new OrderLayer(_scene.Terrain);
        _scene.AddLayer(_orders);
        _infra = new InfraLayer(_scene.Terrain);
        _scene.AddLayer(_infra);
        _detail = new DetailTracker(_scene.Ground.Surface.Frame, _scene.Cells);
        _details = MapDetails.AddTo(this, _scene, content.Details);
        _playback = new PlaybackLayer(_scene.Terrain);
        _scene.AddLayer(_playback);
        _wrecks = new WreckLayer(_scene.Terrain, _units.Kit, () => _units.SymbolsRaised);
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        _rig.Configure(frame.WorldWidth, frame.WorldDepth, false, "wide", (0.0, 0.0), turn);
    }

    /// <summary>Advances the scene by one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Does what the world map does for one scene: columns, look bands, hints, pixel size, coin facing and size, ripples and details. The detail level is always the close one, because a battle is always close.</para>
    /// <para>When to use: Each frame, by Godot.</para>
    /// <para>Expected outcome: The scene follows the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_scene is null)
        {
            return;
        }

        _pan.Follow(ViewShift?.Invoke() ?? 0f);
        ShowFill(InspectionKey.IsHeld(_rig.GetViewport()));
        double height = Math.Max(1.0, _rig.GetViewport().GetVisibleRect().Size.Y);
        _scene.Terrain.PlaceColumns(0.0);
        _bands.Update(_rig.Pose, _rig.Aspect, _scene.Ground.Surface.Frame, _scene.Terrain);
        _scene.ShowHintsFor(_rig.Pose.Distance);
        _scene.Terrain.SetPixelWorld(_pan.UnitsPerPixel(height));
        _units.Face(_rig.Pose.RotationDegrees);
        _units.Tick(delta);
        _units.SetScreenScale(_rig.Pose.Distance, height);
        _detail.Update(_rig.Pose, _rig.Aspect);
        _scene.Terrain.SetRippleStrength(_detail.RippleStrength);
        _infra.SetClose(true);
        _details.Update(new MapDetailLevel(_detail.Level.Zoom, true), _rig.Pose, _rig.Aspect);
    }

    /// <summary>Draws a battle view.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the coins, the fortification ticks, the infrastructure and the urban blocks. Each layer rebuilds only when its rows changed.</para>
    /// <para>When to use: When the battle opens, after each beat and when a view refreshes it.</para>
    /// <para>Expected outcome: The scene shows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The piles of the view.</param>
    /// <param name="view">The view.</param>
    public void Show(BattleUnitBoard board, BattleView view)
    {
        _board = board;
        _view = view;
        _units.Show(board);
        _input?.SetBoard(board);
        _marks.Show(_held ? [] : BattleGround.Ticks(view));
        _infra.ShowClose(BattleGround.Infrastructure(view, _named));
        ShowBlocks(BattleGround.UrbanSpots(view, _scene.Ground.Surface, _named));
    }

    /// <summary>Fits the camera to the living units.</summary>
    /// <remarks>
    /// <para>Purpose: Frames the units with the padding that <see cref="UnitFits"/> gives.</para>
    /// <para>When to use: When the player's option to frame units is on.</para>
    /// <para>Expected outcome: The camera glides to the units. Nothing changes when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board whose piles are framed.</param>
    public void FitUnits(BattleUnitBoard board)
    {
        Vector2 window = _rig.GetViewport().GetVisibleRect().Size;
        if (UnitFits.Of(_scene.Ground.Surface.Frame, [.. board.Piles.Select(pile => pile.Cell)], window.X, window.Y) is not { } fit)
        {
            return;
        }

        _rig.FitTo(fit);
        _pan.Shifted = 0f;
    }

    /// <summary>Hides or shows the terrain fill and the fortification ticks.</summary>
    /// <remarks>
    /// <para>Purpose: Holding T hides them, and other layer keys do nothing in a battle.</para>
    /// <para>When to use: Each frame, with the key's state.</para>
    /// <para>Expected outcome: The ground and the ticks change only when the key changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="held">Whether T is held.</param>
    private void ShowFill(bool held)
    {
        if (held == _held || _view is not { } view)
        {
            return;
        }

        _held = held;
        RepaintLooks();
        _marks.Show(held ? [] : BattleGround.Ticks(view));
    }

    /// <summary>Applies the ground looks of the open battle again.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the fill key and by a palette change, because the ground colors are in the looks.</para>
    /// <para>When to use: When the key changes and after the scene recolored.</para>
    /// <para>Expected outcome: The ground shows the battle's terrain, or the unexplored color while T is held. Nothing happens before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void RepaintLooks()
    {
        if (_view is not { } view)
        {
            return;
        }

        ImmutableArray<CellLook> looks = BattleGround.Looks(view, _scene.Cells);
        _scene.ApplyLooks(_held ? [.. looks.Select(look => look with { Ground = TerrainPalette.Unexplored, Terrain = null })] : looks);
    }

    /// <summary>Changes the relief setting of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A change in the Settings dialog reaches the battle too.</para>
    /// <para>When to use: When the setting changes.</para>
    /// <para>Expected outcome: The ground is exaggerated as set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The setting.</param>
    public void SetRelief(ReliefExaggeration relief) => _scene.SetRelief(relief);

    /// <summary>Gives the meters on the ground under one pixel of the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the scale bar.</para>
    /// <para>When to use: Each frame that the bar shows.</para>
    /// <para>Expected outcome: Meters per pixel, or 0 when the height is not positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewportHeight">The window's height in pixels.</param>
    public double MetersPerPixel(double viewportHeight) =>
        viewportHeight <= 0.0 ? 0.0 : _pan.UnitsPerPixel(viewportHeight) / _scene.Ground.Surface.Frame.UnitsPerMeter;

    /// <summary>Makes this scene's camera the current one.</summary>
    /// <remarks>
    /// <para>Purpose: Two cameras live in one viewport, and the one that was made current last wins.</para>
    /// <para>When to use: When the battle opens.</para>
    /// <para>Expected outcome: The battle camera is the current one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void MakeCurrent() => _rig.GetNode<Camera3D>("Camera").MakeCurrent();

    /// <summary>Prepares the lines and marks of a script.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: When a beat's playback starts.</para>
    /// <para>Expected outcome: The layer holds the lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The script.</param>
    public void PreparePlayback(PlaybackScript script) => _playback.Prepare(script.Lines, script.Marks);

    /// <summary>Does nothing, because a battle has no sight lines.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: Never for a battle, which gives no sight lines.</para>
    /// <para>Expected outcome: Nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    public void PrepareSights(SightLines lines)
    {
    }

    /// <summary>Draws one moment of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: The coins, lines and wrecks show the moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board that the beat started from.</param>
    /// <param name="moment">The moment.</param>
    public void ShowMoment(IUnitBoard before, PlaybackMoment moment)
    {
        _units.ShowMoment(before, moment);
        _playback.Show(moment);
        _wrecks.Show(before, moment.Wrecks, _rig.Pose.RotationDegrees);
    }

    /// <summary>Clears what a playback drew.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: When a playback ends or is abandoned.</para>
    /// <para>Expected outcome: No line or wreck is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndPlayback()
    {
        _playback.Clear();
        _wrecks.Clear();
    }

    /// <summary>Gives where a cell is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The documentation pictures rest the pointer on a cell and crop around it.</para>
    /// <para>When to use: After the scene is built.</para>
    /// <para>Expected outcome: A viewport position, or null when the cell is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public Vector2? ScreenOf(HexCell cell)
    {
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        Node3D column = _scene.Terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        var local = new Vector3((float)at.X, (float)_scene.Ground.HeightAt(at.X, at.Z), (float)at.Z);
        return _rig.ScreenOf(column.ToGlobal(local));
    }

    /// <summary>Fits the camera to some cells.</summary>
    /// <remarks>
    /// <para>Purpose: The documentation pictures frame a unit and its destination.</para>
    /// <para>When to use: After the scene is built.</para>
    /// <para>Expected outcome: The camera glides to the cells. Nothing changes when none lies on the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells to frame.</param>
    public void FitCells(ImmutableArray<HexCell> cells)
    {
        Vector2 window = _rig.GetViewport().GetVisibleRect().Size;
        if (UnitFits.Of(_scene.Ground.Surface.Frame, cells, window.X, window.Y) is { } fit)
        {
            _rig.FitTo(fit);
            _pan.Shifted = 0f;
        }
    }

    /// <summary>Gives the screen point under the coin of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: The point, or null when the cell is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public Vector2? CoinBottomOf(HexCell cell) => MapScreenPoints.CoinBottomOf(_scene, _rig, cell);

    /// <summary>Tells whether a side's coins are drawn mirrored.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="IPlaybackMap"/>.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: What the board on screen says, and true for Neutral before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    public bool IsMirrored(Owner owner) => _board?.IsMirrored(owner) ?? owner.Seat is null;

    /// <summary>Sends the blocks that changed to the hint layer.</summary>
    /// <remarks>
    /// <para>Purpose: A cell whose block went away, as rubble does, gets an empty row.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Only changed cells are sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The spots that should show.</param>
    private void ShowBlocks(ImmutableDictionary<HexCell, HintSpot> wanted)
    {
        Dictionary<HexCell, ImmutableArray<HintSpot>> changed = [];
        foreach ((HexCell cell, HintSpot spot) in wanted)
        {
            if (!_blocks.TryGetValue(cell, out HintSpot? held) || !Equals(held, spot))
            {
                changed[cell] = [spot];
            }
        }

        foreach (HexCell cell in _blocks.Keys.Where(cell => !wanted.ContainsKey(cell)))
        {
            changed[cell] = [];
        }

        _blocks = wanted;
        if (changed.Count > 0)
        {
            _scene.ShowBlocks(changed);
        }
    }
}
