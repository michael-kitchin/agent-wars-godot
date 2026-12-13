using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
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
internal sealed partial class MatchMap : Node3D
{
    /// <summary>The sun.</summary>
    private DirectionalLight3D _sun = null!;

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
    private string _view = "middle";

    /// <summary>The hex that is selected.</summary>
    private HexCell? _selected;

    /// <summary>Tells whether a board has been drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for the first view to be drawn.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: True after the first <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _board is not null;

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
        _sun = MapLighting.AddTo(this);
        _rig = new CameraRig { Name = "CameraRig" };
        AddChild(_rig);
        _scene = new MapScene { Name = "Strategic" };
        AddChild(_scene);
        _scene.Build(content);
        _units = new UnitLayer(_scene.Terrain);
        _marks = new MarkLayer(_scene.Terrain);
        _scene.AddLayer(_units);
        _scene.AddLayer(_marks);
        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, view, (0.0, 0.0), turn);
        _view = string.Equals(view, "wide", StringComparison.Ordinal) ? "middle" : view;
        _rig.Clicked += OnClicked;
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
        if (_rig is not null)
        {
            _rig.Clicked -= OnClicked;
        }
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
        if (_scene is null)
        {
            return;
        }

        _scene.Terrain.PlaceColumns(_scene.Ground.Surface.Frame.Wraps ? CameraFootprint.MiddleX(_rig.Pose, _rig.Aspect) : 0.0);
        _sun.DirectionalShadowMaxDistance = (float)(_rig.Pose.Distance * 1.5);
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
        ApplyLooks();
        _units.Show(board);
        _marks.Show(board);
        if (first)
        {
            Frame(board, look);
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
        HexCell? target = look ?? (focus.IsDefaultOrEmpty ? null : focus[0]);
        if (target is not HexCell cell)
        {
            return;
        }

        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        WorldPoint point = frame.WorldAt(HexGrid.Center(cell));
        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _view, (point.X, point.Z), 0.0);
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
            looks[index] = _board.LookOf(cell, _selected == cell);
        }

        _scene.ApplyLooks(looks);
    }

    /// <summary>Selects the hex under a click, or clears the selection on empty ground.</summary>
    /// <remarks>
    /// <para>Purpose: A first answer to a click, until selection has its own screen.</para>
    /// <para>When to use: When the camera rig reports a click that was not a drag.</para>
    /// <para>Expected outcome: The picked hex is highlighted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The click position in the window.</param>
    private void OnClicked(Vector2 screen)
    {
        _selected = _scene.PickAt(_rig.RayAt(screen));
        ApplyLooks();
    }
}
