using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Follows the camera and says what the map shows at its distance.</summary>
/// <remarks>
/// <para>Purpose: Finds the strategic hex in the middle of the view, feeds its span to the <see cref="DetailView"/>, and keeps the zoom and the answer as one <see cref="MapDetailLevel"/>. The airport, seaport and city marks, and later the lines and names, read that level.</para>
/// <para>When to use: A match map makes one for its scene and calls <see cref="Update"/> each frame.</para>
/// <para>Expected outcome: The level changes only when the pose or the window's shape changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DetailTracker
{
    /// <summary>The scene's surface frame.</summary>
    private readonly SurfaceFrame _frame;

    /// <summary>The map's strategic hexes, to tell a hex of the map from empty ground.</summary>
    private readonly HashSet<HexCell> _cells;

    /// <summary>The resolution of the strategic hexes.</summary>
    private readonly int _resolution;

    /// <summary>The detail view's hysteresis.</summary>
    private readonly DetailView _view;

    /// <summary>The camera's largest distance for the window shape in <see cref="_aspect"/>.</summary>
    private double _maxDistance;

    /// <summary>The pose that the level was last worked out for.</summary>
    private CameraPose? _pose;

    /// <summary>The window shape that the level was last worked out for.</summary>
    private double _aspect;

    /// <summary>Creates a tracker for a scene.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the median hex span once.</para>
    /// <para>When to use: Once, when the scene is built.</para>
    /// <para>Expected outcome: A tracker that shows no detail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The scene's surface frame.</param>
    /// <param name="cells">The map's strategic hexes.</param>
    public DetailTracker(SurfaceFrame frame, ImmutableArray<HexCell> cells)
    {
        _frame = frame;
        _cells = [.. cells];
        _resolution = cells.IsDefaultOrEmpty ? 0 : cells[0].Resolution;
        _view = new DetailView(HexSpan.Median(frame, cells));
        Level = MapDetailLevel.At(CameraPose.MinDistance * 10.0, frame.UnitsPerMeter, false);
    }

    /// <summary>What the map shows at the camera's last pose.</summary>
    /// <remarks>
    /// <para>Purpose: The layers read it each frame.</para>
    /// <para>When to use: After <see cref="Update"/>.</para>
    /// <para>Expected outcome: The zoom and the detail view's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapDetailLevel Level { get; private set; }

    /// <summary>How strong the sea's ripples are at the camera's last pose.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain's shader scales its ripples by it.</para>
    /// <para>When to use: After <see cref="Update"/>.</para>
    /// <para>Expected outcome: A number from 0 to 1, as <see cref="SeaRipples.Strength"/> gives it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double RippleStrength { get; private set; }

    /// <summary>Works out the level for the camera's pose.</summary>
    /// <remarks>
    /// <para>Purpose: Looks up the hex under the camera's target and asks the detail view, and works out the strength of the sea's ripples, but only when the pose or the window's shape changed.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: <see cref="Level"/> is current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width over its height.</param>
    public void Update(CameraPose pose, double aspect)
    {
        if (_pose == pose && _aspect == aspect)
        {
            return;
        }

        if (_aspect != aspect)
        {
            _maxDistance = new CameraLimits(_frame.WorldWidth, _frame.WorldDepth, _frame.Wraps, aspect).MaxDistance;
        }

        _pose = pose;
        _aspect = aspect;
        RippleStrength = SeaRipples.Strength(pose.Distance, _maxDistance);
        double? span = null;
        LatLng under = _frame.LatLngAtWorld(pose.TargetX, pose.TargetZ);
        if (double.IsFinite(under.Latitude) && double.IsFinite(under.Longitude) && Math.Abs(under.Latitude) <= 90.0)
        {
            HexCell middle = HexGrid.CellAt(under, _resolution);
            if (_cells.Contains(middle))
            {
                span = HexSpan.Of(_frame, middle).Span;
            }
        }

        bool detail = _view.Update(span, pose.Distance, aspect);
        Level = MapDetailLevel.At(pose.Distance, _frame.UnitsPerMeter, detail);
    }
}
