using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The lines and names that lie over a strategic map's ground.</summary>
/// <remarks>
/// <para>Purpose: The one thing that <c>MatchMap</c> knows of borders, roads, railways and names. It starts reading their packs on a worker when the map is built, so a match never waits for them, and it shows and hides each kind by what the zoom shows. Until the first view of everything is drawn it stays in the group <see cref="MapMeasurement.LoadingGroup"/>, so that a picture or a measurement does not start before it.</para>
/// <para>When to use: <see cref="AddTo"/> once when the map is built, then <see cref="Update"/> each frame.</para>
/// <para>Expected outcome: Lines that appear when the load is done. A failed or cancelled load logs the error, leaves the group and shows nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapDetails : Node
{
    /// <summary>The map's scene, which holds the terrain and the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The layers hang on the terrain and read the ground.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The scene given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapScene _scene;

    /// <summary>Stops the worker when the match is left.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left while the packs are still read must not keep a worker busy.</para>
    /// <para>When to use: By <see cref="_ExitTree"/>.</para>
    /// <para>Expected outcome: Cancelled when the node leaves the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancel = new();

    /// <summary>The worker's task, or null when there is nothing to read.</summary>
    /// <remarks>
    /// <para>Purpose: Polled each frame until it is done.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null for a scene with no <see cref="MapDetailSource"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task<GroundLineSet>? _load;

    /// <summary>The layer of lines, once the worker is done.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the lines.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null until the load succeeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private GroundLineLayer? _lines;

    /// <summary>The worker that reads the names, or null when there is nothing to read.</summary>
    /// <remarks>
    /// <para>Purpose: Polled each frame until it is done. The names load apart from the lines, so a slow pack of one does not hold the other.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null for a scene with no <see cref="MapDetailSource"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task<PlaceNameData>? _namesLoad;

    /// <summary>The layer of names, once the worker is done.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the place names and the city names.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null until the load succeeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PlaceNameLayer? _names;

    /// <summary>Whether the lines and names are switched on.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetShown"/> sets it.</para>
    /// <para>When to use: By <see cref="SetShown"/>.</para>
    /// <para>Expected outcome: True at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _shown = true;

    /// <summary>Whether the city names are switched on.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetCityNamesShown"/> may be called before the names are read, so the layer takes it when it is made.</para>
    /// <para>When to use: By <see cref="SetCityNamesShown"/>.</para>
    /// <para>Expected outcome: True at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _cityNamesShown = true;

    /// <summary>The test of an explored hex, kept for a layer that is made later.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetExplored"/> may be called before the names are read.</para>
    /// <para>When to use: By <see cref="TakeNames"/>.</para>
    /// <para>Expected outcome: Every hex explored until a board is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Func<HexCell, bool> _explored = _ => true;

    /// <summary>The boxes that names keep clear of, kept for a layer that is made later.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetReserved"/> may be called before the names are read.</para>
    /// <para>When to use: By <see cref="TakeNames"/>.</para>
    /// <para>Expected outcome: No box until one is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlyList<PlaceNameBox> _reserved = [];

    /// <summary>Makes the node and starts the worker.</summary>
    /// <remarks>
    /// <para>Purpose: Reading starts at once, off the main thread.</para>
    /// <para>When to use: By <see cref="AddTo"/>.</para>
    /// <para>Expected outcome: A node in the loading group, or one with nothing to do when there is no source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The map's scene.</param>
    /// <param name="source">What to read, or null.</param>
    /// <param name="requestDistance">The camera distance past which the line tiles are not asked for.</param>
    private MapDetails(MapScene scene, MapDetailSource? source, double requestDistance)
    {
        _scene = scene;
        _requestDistance = requestDistance;
        Name = "MapDetails";
        if (source is null)
        {
            return;
        }

        DrawnGround ground = scene.Ground;
        CancellationToken token = _cancel.Token;
        _load = Task.Run(() => GroundLineSet.Read(source, ground, token), token);
        _namesLoad = Task.Run(() => PlaceNameData.Read(source, ground.Surface.Frame, token), token);
        AddToGroup(MapMeasurement.LoadingGroup);
    }

    /// <summary>The camera distance past which the line tiles are not asked for.</summary>
    private readonly double _requestDistance;

    /// <summary>The bar over the map area that shows while the lines and names first load.</summary>
    private readonly AgentWars.Godot.Chrome.Progress.MapAreaWork _work = new();

    /// <summary>Makes the details of a map and adds them to a parent.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <c>MatchMap</c> hold one field and make it with one call.</para>
    /// <para>When to use: Once, after the map's scene is built.</para>
    /// <para>Expected outcome: The node, in the tree under the parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The node that holds the details.</param>
    /// <param name="scene">The map's scene.</param>
    /// <param name="source">What to read, or null.</param>
    /// <param name="viewShift">How far the console moves the picture left, which gives the visible map that the bar centers in, or null for the whole window.</param>
    /// <param name="requestDistance">The camera distance past which the line tiles are not asked for: the world map's own reach by default, and infinity for a battle, which draws every feature at every distance.</param>
    public static MapDetails AddTo(Node parent, MapScene scene, MapDetailSource? source, Func<float>? viewShift = null, double requestDistance = AgentWars.Presentation.Lines.LineTileScheduler.RequestDistance)
    {
        var details = new MapDetails(scene, source, requestDistance);
        details._work.ViewShift = viewShift;
        parent.AddChild(details);
        details.AddChild(details._work);
        return details;
    }

    /// <summary>Switches every line and name on or off, the coastline too.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client hide what lies over the ground.</para>
    /// <para>When to use: By the client's settings, when they need it.</para>
    /// <para>Expected outcome: Lines and names hidden or shown at the next <see cref="Update"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw them.</param>
    public void SetShown(bool shown)
    {
        _shown = shown;
        _lines?.SetShown(shown);
        _names?.SetShown(shown);
        _scene.Terrain.ShowCoastline(shown);
    }

    /// <summary>Switches the city names on or off.</summary>
    /// <remarks>
    /// <para>Purpose: While the key T is held, city names give way to the hex codes. Only the city names hide: the yellow disks, the other names and every line stay.</para>
    /// <para>When to use: By the key T of the inspection layers.</para>
    /// <para>Expected outcome: The city names hide or show at the next working-out of the names, or from the start when they are still being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw the city names.</param>
    public void SetCityNamesShown(bool shown)
    {
        _cityNamesShown = shown;
        _names?.SetCityNamesShown(shown);
    }

    /// <summary>Gives the names the explored hexes of the board that is shown.</summary>
    /// <remarks>
    /// <para>Purpose: City names show only on explored hexes.</para>
    /// <para>When to use: Each time the match map shows a board.</para>
    /// <para>Expected outcome: The city names follow the board at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="explored">Tells whether a strategic hex is explored. It must be safe to call from a worker.</param>
    public void SetExplored(Func<HexCell, bool> explored)
    {
        _explored = explored;
        _names?.SetExplored(explored);
    }

    /// <summary>Sets the boxes on the screen that names keep clear of.</summary>
    /// <remarks>
    /// <para>Purpose: Other layers' labels, which place names must not cover.</para>
    /// <para>When to use: When those labels change. The inspection layer sets the boxes of its hex codes, labels and icons.</para>
    /// <para>Expected outcome: The names move off the boxes at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reserved">The boxes in screen pixels.</param>
    public void SetReserved(IReadOnlyList<PlaceNameBox> reserved)
    {
        _reserved = reserved;
        _names?.SetReserved(reserved);
    }

    /// <summary>Follows the camera and the zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the finished load, shows and hides the kinds, and keeps the loading group right.</para>
    /// <para>When to use: Each frame, from <c>MatchMap</c>.</para>
    /// <para>Expected outcome: The layers show what the level and the camera's footprint ask for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">What the zoom shows.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width over its height.</param>
    public void Update(MapDetailLevel level, CameraPose pose, double aspect)
    {
        if (_load is not null && _lines is null && _load.IsCompleted)
        {
            TakeLoad();
        }

        if (_namesLoad is not null && _names is null && _namesLoad.IsCompleted)
        {
            TakeNames();
        }

        bool complete = _load is null || _lines is not null;
        if (_lines is not null)
        {
            ImmutableArray<(double X, double Z)> corners = CameraFootprint.Corners(pose, aspect);
            var footprint = new GroundRect(corners.Min(corner => corner.X), corners.Min(corner => corner.Z), corners.Max(corner => corner.X), corners.Max(corner => corner.Z));
            complete &= _lines.Update(level, footprint, pose.Distance, (pose.TargetX, pose.TargetZ));
        }

        if (_names is not null)
        {
            _names.Update(level, pose, aspect, GetViewport().GetVisibleRect().Size);
            complete &= _names.IsReady;
        }

        complete &= _namesLoad is null || _names is not null;
        if (complete && IsInGroup(MapMeasurement.LoadingGroup))
        {
            RemoveFromGroup(MapMeasurement.LoadingGroup);
        }
        else if (!complete && !IsInGroup(MapMeasurement.LoadingGroup))
        {
            AddToGroup(MapMeasurement.LoadingGroup);
        }
    }

    /// <summary>Takes the details out of the loading group.</summary>
    /// <remarks>
    /// <para>Purpose: A battle covers the map, and its details do not update then. A screenshot must not wait for them.</para>
    /// <para>When to use: When a battle covers the map. The next <see cref="Update"/> puts the details back when they still load.</para>
    /// <para>Expected outcome: The details are not in <see cref="MapMeasurement.LoadingGroup"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Release()
    {
        if (IsInGroup(MapMeasurement.LoadingGroup))
        {
            RemoveFromGroup(MapMeasurement.LoadingGroup);
        }
    }

    /// <summary>Shows the bar while the workers still read the lines and names.</summary>
    /// <remarks>
    /// <para>Purpose: The first read of the packs can take 10 seconds on the global map, and nothing else on screen says so. A later recomputation after a camera move is quick and shows nothing.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The bar over the map area flows after 2 seconds while a worker runs, and hides when both have ended, also when one failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta) => _work.TrackBar(_load is { IsCompleted: false } || _namesLoad is { IsCompleted: false });

    /// <summary>Stops the worker and frees the meshes when the match is left.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left, also while the packs are still read, must leave no work and no meshes behind.</para>
    /// <para>When to use: By the engine, when the node leaves the tree.</para>
    /// <para>Expected outcome: The worker is cancelled and the meshes are queued to be freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _cancel.Cancel();
        _lines?.Dispose();
        _names?.Dispose();
    }

    /// <summary>Takes the worker's result, or logs why there is none.</summary>
    /// <remarks>
    /// <para>Purpose: A failed or cancelled load must leave the loading group, or a picture or a measurement would wait for ever.</para>
    /// <para>When to use: By <see cref="Update"/>, once the task is completed.</para>
    /// <para>Expected outcome: The layer on success. Otherwise the error is logged, nothing is drawn and the group is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TakeLoad()
    {
        if (_load!.IsCompletedSuccessfully)
        {
            _lines = new GroundLineLayer(_scene.Terrain, _load.Result, _scene.Ground, _requestDistance);
            _lines.SetShown(_shown);
            _scene.AddLayer(_lines);
            return;
        }

        if (_load.IsFaulted)
        {
            GameLog.Error(_load.Exception!.GetBaseException(), "The map's lines could not be read, so the map has none.");
        }

        _load = null;
    }

    /// <summary>Takes the names that the worker read, or logs why there are none.</summary>
    /// <remarks>
    /// <para>Purpose: A failed or cancelled load must not hold the map in its loading state.</para>
    /// <para>When to use: By <see cref="Update"/>, once the task is completed.</para>
    /// <para>Expected outcome: The layer on success. Otherwise the error is logged and no name is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void TakeNames()
    {
        if (_namesLoad!.IsCompletedSuccessfully)
        {
            _names = new PlaceNameLayer(_scene.Terrain, _namesLoad.Result, _scene.Ground);
            _names.SetShown(_shown);
            _names.SetCityNamesShown(_cityNamesShown);
            _names.SetExplored(_explored);
            _names.SetReserved(_reserved);
            _scene.AddLayer(_names);
            return;
        }

        if (_namesLoad.IsFaulted)
        {
            GameLog.Error(_namesLoad.Exception!.GetBaseException(), "The map's place names could not be read, so the map has none.");
        }

        _namesLoad = null;
    }
}
