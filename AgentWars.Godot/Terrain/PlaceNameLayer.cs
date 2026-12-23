using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the place names and the city names on the map as labels that stand on the ground.</summary>
/// <remarks>
/// <para>Purpose: Draws what <see cref="PlaceNameFrame"/> decides. Each name is a <see cref="Label3D"/> of fixed screen size, billboarded, with no depth test and a linear filter without mipmaps, drawn at twice its size and half its pixel size so that it stays sharp. It is a child of its terrain column at the ground's height, so it moves with the map between updates, and the shift that the placement gave it is applied as the label's offset on the screen.</para>
/// <para>When to use: One for a map. <see cref="Update"/> each frame; it works the names out on a worker when the camera, the window, the level or the explored hexes have changed, at most once in six frames while the camera moves and once when it stops.</para>
/// <para>Expected outcome: Names at their places. Labels are kept by the feature, so text is not shaped again when a name stays.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlaceNameLayer : IGroundLayer, IPaletteLayer, IDisposable
{
    /// <summary>The frames between two workings-out while the camera moves.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cost of the names to a part of each frame.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int FramesBetween = 6;

    /// <summary>The most labels that one frame makes or takes from the pool.</summary>
    /// <remarks>
    /// <para>Purpose: Shaping the text of a new label is the costly part of showing a name, so a result with many new names is shown over a few frames.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NewLabelsPerFrame = 16;

    /// <summary>The terrain that holds the labels.</summary>
    /// <remarks>
    /// <para>Purpose: Its columns' offsets place the names on the copy of the land in view.</para>
    /// <para>When to use: By <see cref="Start"/>.</para>
    /// <para>Expected outcome: The map's terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TerrainView _terrain;

    /// <summary>The pack and the city table.</summary>
    /// <remarks>
    /// <para>Purpose: What the frames are made from.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Read on a worker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly PlaceNameData _data;

    /// <summary>The fonts.</summary>
    /// <remarks>
    /// <para>Purpose: The labels' fonts and the measuring of text.</para>
    /// <para>When to use: By <see cref="Start"/>, and by the labels.</para>
    /// <para>Expected outcome: Made with the layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly NameFonts _fonts = new();

    /// <summary>The labels that show the names.</summary>
    /// <remarks>
    /// <para>Purpose: Makes, reuses, moves and hides the engine's labels.</para>
    /// <para>When to use: By <see cref="Apply"/>, <see cref="SetShown"/> and <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: One visible label for each name that is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly PlaceNameLabels _labels;

    /// <summary>Stops the worker when the match is left.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left must not keep a worker busy.</para>
    /// <para>When to use: By <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: Cancelled by <see cref="Dispose"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancel = new();

    /// <summary>The drawn ground.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the height under a name and the frame.</para>
    /// <para>When to use: By <see cref="Update"/> and <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Replaced by <see cref="Refresh"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private DrawnGround _ground;

    /// <summary>The working-out that is under way, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Polled each frame.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: At most one at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task<PlaceNameFrameResult>? _job;

    /// <summary>What the running working-out was made for.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes <see cref="_computed"/> when the job is taken.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set with <see cref="_job"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private FrameKey _jobKey;

    /// <summary>The result that is being shown over several frames, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the names, the key and how far the showing has come.</para>
    /// <para>When to use: By <see cref="Update"/> and <see cref="Apply"/>.</para>
    /// <para>Expected outcome: Null when every name of the last result is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PendingNames? _pending;

    /// <summary>What the labels now on show were made for.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether anything has changed.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Null before the first result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private FrameKey? _computed;

    /// <summary>What the last frame saw.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether the camera is still moving.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The key of the previous call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private FrameKey? _seen;

    /// <summary>The frames since the last working-out began.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps to one working-out in six frames while the camera moves.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Large at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _framesSince = FramesBetween;

    /// <summary>What the last working-out remembers.</summary>
    /// <remarks>
    /// <para>Purpose: Names keep their anchor and shift.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PlaceNameMemory _memory = PlaceNameMemory.Empty;

    /// <summary>Whether names are switched on.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="SetShown"/> sets it.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: True at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _shown = true;

    /// <summary>Whether the city names are switched on.</summary>
    /// <remarks>
    /// <para>Purpose: While T is held the city names give way to the hex codes.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: True at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _cityNamesShown = true;

    /// <summary>Counts changes of the explored hexes, the reserved boxes and the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Part of the key, so that such a change causes a new working-out.</para>
    /// <para>When to use: By the setters and <see cref="Update"/>.</para>
    /// <para>Expected outcome: Grows by one for each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _version;

    /// <summary>Tells whether a strategic hex is explored.</summary>
    /// <remarks>
    /// <para>Purpose: City names show only on explored hexes.</para>
    /// <para>When to use: By the worker.</para>
    /// <para>Expected outcome: Replaced with each board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Func<HexCell, bool> _explored = _ => true;

    /// <summary>The boxes that names must keep clear of.</summary>
    /// <remarks>
    /// <para>Purpose: Other layers' labels.</para>
    /// <para>When to use: By the worker.</para>
    /// <para>Expected outcome: Empty for now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlyList<PlaceNameBox> _reserved = [];

    /// <summary>Makes the layer.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the fonts on the main thread.</para>
    /// <para>When to use: Once, when the data has been read.</para>
    /// <para>Expected outcome: A layer with no labels yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="data">The pack and the city table.</param>
    /// <param name="ground">The drawn ground.</param>
    public PlaceNameLayer(TerrainView terrain, PlaceNameData data, DrawnGround ground)
    {
        _terrain = terrain;
        _data = data;
        _ground = ground;
        _labels = new PlaceNameLabels(terrain, _fonts);
    }

    /// <summary>Whether a first result has been drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The map stays in its loading state until the first names are placed.</para>
    /// <para>When to use: By <see cref="MapDetails"/>.</para>
    /// <para>Expected outcome: True after the first result, or when names are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsReady => !_shown || _computed is not null;

    /// <summary>Switches every name on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client hide what lies over the ground.</para>
    /// <para>When to use: By <see cref="MapDetails.SetShown"/>.</para>
    /// <para>Expected outcome: Hidden labels now, and a new working-out when shown again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw them.</param>
    public void SetShown(bool shown)
    {
        _shown = shown;
        _pending = null;
        _version++;
        if (!shown)
        {
            _labels.ReleaseAll();
        }
    }

    /// <summary>Switches the city names on or off.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="MapDetails.SetCityNamesShown"/>.</para>
    /// <para>When to use: By it.</para>
    /// <para>Expected outcome: A new working-out at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw the city names.</param>
    public void SetCityNamesShown(bool shown)
    {
        _cityNamesShown = shown;
        _version++;
    }

    /// <summary>Gives the layer the explored hexes of a new board.</summary>
    /// <remarks>
    /// <para>Purpose: City names show only on explored hexes.</para>
    /// <para>When to use: Each time the board changes.</para>
    /// <para>Expected outcome: A new working-out at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="explored">Tells whether a strategic hex is explored. It must be safe to call from a worker.</param>
    public void SetExplored(Func<HexCell, bool> explored)
    {
        _explored = explored;
        _version++;
    }

    /// <summary>Sets the boxes that names keep clear of.</summary>
    /// <remarks>
    /// <para>Purpose: Other layers' labels, such as the inspection labels, which names must not cover.</para>
    /// <para>When to use: When those labels change.</para>
    /// <para>Expected outcome: A new working-out at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reserved">The boxes in screen pixels.</param>
    public void SetReserved(IReadOnlyList<PlaceNameBox> reserved)
    {
        _reserved = reserved;
        _version++;
    }

    /// <summary>Takes a new drawn ground.</summary>
    /// <remarks>
    /// <para>Purpose: A new relief exaggeration moves every name up or down.</para>
    /// <para>When to use: By the scene when the exaggeration changes.</para>
    /// <para>Expected outcome: A new working-out at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground.</param>
    public void Refresh(DrawnGround ground)
    {
        _ground = ground;
        _version++;
    }

    /// <summary>Colors the names again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A palette change gives the names new inks. The labels restyle themselves when a working-out is applied, so this asks for a new one.</para>
    /// <para>When to use: By the scene, after the palette changed.</para>
    /// <para>Expected outcome: A new working-out at the next update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Repaint() => _version++;

    /// <summary>Follows the camera and shows the names.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a finished working-out, and starts a new one when the key has changed and the camera has stopped or six frames have passed.</para>
    /// <para>When to use: Each frame, from <see cref="MapDetails"/>.</para>
    /// <para>Expected outcome: Labels that show the names of the latest working-out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">What the zoom shows.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width over its height.</param>
    /// <param name="viewport">The window's size in pixels.</param>
    public void Update(MapDetailLevel level, CameraPose pose, double aspect, Vector2 viewport)
    {
        if (!_shown)
        {
            return;
        }

        var key = new FrameKey(pose, viewport.X, viewport.Y, level, _version, level.ShowsCityNames(_cityNamesShown));
        _framesSince++;
        if (_pending is not null)
        {
            Apply(_pending);
        }

        if (_job is { IsCompleted: true })
        {
            Take();
        }

        bool moving = _seen is { } seen && seen != key;
        _seen = key;
        if (_job is not null || _computed == key)
        {
            return;
        }

        if (moving && _framesSince < FramesBetween)
        {
            return;
        }

        Start(key, aspect);
    }

    /// <summary>Stops the worker and frees the labels.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is left must leave no work and no labels behind.</para>
    /// <para>When to use: When the match is left.</para>
    /// <para>Expected outcome: The worker is cancelled and the labels are queued to be freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _cancel.Cancel();
        _labels.Dispose();
        _cancel.Dispose();
    }

    /// <summary>Starts a working-out of the names on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a copy of everything the frame reads, so that the worker never touches the engine's nodes. Only the text measuring touches the fonts, which the text server guards.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: A job in <see cref="_job"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">What the working-out is for.</param>
    /// <param name="aspect">The window's width over its height.</param>
    private void Start(FrameKey key, double aspect)
    {
        _framesSince = 0;
        _jobKey = key;
        SurfaceFrame frame = _ground.Surface.Frame;
        var projection = new NameProjection(_ground, _terrain.ColumnOffsets(), new CameraProjector(key.Pose, key.Width, key.Height));
        var view = new PlaceNameView(key.Width, key.Height);
        GeographicView geography = NameProjection.ViewOf(frame, key.Pose, aspect);
        PlaceNameData data = _data;
        NameFonts fonts = _fonts;
        Func<HexCell, bool> explored = _explored;
        IReadOnlyList<PlaceNameBox> reserved = _reserved;
        PlaceNameMemory memory = _memory;
        MapDetailLevel level = key.Level;
        bool cities = key.Cities;
        _job = Task.Run(
            () => PlaceNameFrame.Work(new PlaceNameFrameInput
            {
                Level = level,
                View = view,
                Geography = geography,
                Features = data.Pack.Features,
                Project = projection.Anchor,
                MeasureText = fonts.Width,
                Cities = cities ? data.Cities.Spots(explored, projection.Cell, view) : ImmutableArray<CityNameSpot>.Empty,
                Reserved = reserved,
                Memory = memory,
            }),
            _cancel.Token);
    }

    /// <summary>Takes the result of a finished working-out and shows it.</summary>
    /// <remarks>
    /// <para>Purpose: A faulted job is logged once and leaves the names as they were.</para>
    /// <para>When to use: By <see cref="Update"/>, once the job is completed.</para>
    /// <para>Expected outcome: The labels follow the result, and the key is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Take()
    {
        Task<PlaceNameFrameResult> job = _job!;
        _job = null;
        _computed = _jobKey;
        if (job.IsCompletedSuccessfully)
        {
            _memory = job.Result.Memory;
            Apply(new PendingNames(job.Result.Names, _jobKey));
        }
        else if (job.IsFaulted)
        {
            AgentWars.Core.Logging.GameLog.Error(job.Exception!.GetBaseException(), "The place names could not be worked out, so the map shows none.");
        }
    }

    /// <summary>Makes the labels follow a result, a part of it in each frame.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the label of each name by its key, makes new ones from the pool, and hides the others once every name is shown. At most <see cref="NewLabelsPerFrame"/> labels are new in a call, and the rest wait for the next frame.</para>
    /// <para>When to use: By <see cref="Take"/> and <see cref="Update"/>.</para>
    /// <para>Expected outcome: One visible label for each name, when <see cref="_pending"/> is null again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pending">The result and how far it is shown.</param>
    private void Apply(PendingNames pending)
    {
        _pending = pending;
        FrameKey key = pending.Key;
        _labels.SetPixelSize(NameTextSize.PixelSize(CameraPose.FieldOfViewDegrees, key.Height));
        SurfaceFrame frame = _ground.Surface.Frame;
        int made = 0;
        while (pending.Next < pending.Names.Count && made < NewLabelsPerFrame)
        {
            DrawnPlaceName name = pending.Names[pending.Next++];
            if (!ShowAt(name, frame, out double x, out double z, out int column) || !pending.Used.Add(name.Key))
            {
                continue;
            }

            made += _labels.Has(name.Key) ? 0 : 1;
            _labels.Show(name, column, new Vector3((float)x, (float)_ground.HeightAt(x, z), (float)z));
        }

        if (pending.Next < pending.Names.Count)
        {
            return;
        }

        _pending = null;
        _labels.ReleaseExcept(pending.Used);
    }

    /// <summary>Finds where a name stands on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A place name stands at its anchor and a city name at its cell's middle, in the map's own world, in the terrain column that holds it.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The world x and z and the column, or false for a name whose cell is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="x">The world x.</param>
    /// <param name="z">The world z.</param>
    /// <param name="column">The terrain column.</param>
    private bool ShowAt(DrawnPlaceName name, SurfaceFrame frame, out double x, out double z, out int column)
    {
        x = 0;
        z = 0;
        column = 0;
        if (name.Anchor is { } anchor)
        {
            WorldPoint at = frame.WorldAt(new LatLng(Math.Clamp(anchor.Latitude, -NameProjection.MaxLatitude, NameProjection.MaxLatitude), anchor.Longitude));
            (x, z) = (at.X, at.Z);
        }
        else if (_data.CityEntries.TryGetValue(name.Key["city:".Length..], out CityNameEntry? entry))
        {
            (x, z) = (entry.X, entry.Z);
        }
        else
        {
            return false;
        }

        column = TerrainColumns.IndexOf(frame, x);
        return true;
    }

    /// <summary>A result that is shown over several frames.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the names, the key they were made for, the next name to show and the keys shown so far.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: One for each result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Names">The names of the result.</param>
    /// <param name="Key">What the result was made for.</param>
    private sealed record PendingNames(IReadOnlyList<DrawnPlaceName> Names, FrameKey Key)
    {
        /// <summary>The index of the next name to show.</summary>
        /// <remarks>
        /// <para>Purpose: Where the next frame goes on.</para>
        /// <para>When to use: By <see cref="Apply"/>.</para>
        /// <para>Expected outcome: Grows to the number of names.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Next { get; set; }

        /// <summary>The keys of the names shown so far.</summary>
        /// <remarks>
        /// <para>Purpose: The labels of other keys are released at the end.</para>
        /// <para>When to use: By <see cref="Apply"/>.</para>
        /// <para>Expected outcome: One key for each shown name.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HashSet<string> Used { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>What a working-out is made for.</summary>
    /// <remarks>
    /// <para>Purpose: When it changes, the names are worked out again.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Equal for equal input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Pose">The camera's pose.</param>
    /// <param name="Width">The window's width.</param>
    /// <param name="Height">The window's height.</param>
    /// <param name="Level">What the zoom shows.</param>
    /// <param name="Version">The count of changes of the explored hexes, the boxes and the ground.</param>
    /// <param name="Cities">Whether city names are drawn.</param>
    private readonly record struct FrameKey(CameraPose Pose, double Width, double Height, MapDetailLevel Level, int Version, bool Cities);
}
