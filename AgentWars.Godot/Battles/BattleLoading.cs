using AgentWars.Core.Logging;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Battles;

/// <summary>The glide of the world map's camera and the load of a battle scene on a worker.</summary>
/// <remarks>
/// <para>Purpose: Keeps the part of opening a battle that waits, so that <see cref="BattleHost"/> only decides what to do when it is done. The lines of the map are read once for the match, and a load that was given up is kept until it ends, because it may still read the elevation pack.</para>
/// <para>When to use: One for each owner of a battle scene: <see cref="BattleHost"/> and the playback of past battles.</para>
/// <para>Expected outcome: A load that finishes with content, or with nothing when it failed or was cancelled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What a load takes from the match.</param>
internal sealed class BattleLoading(BattleLoadingParts parts) : IDisposable
{
    /// <summary>The seconds that the world map's camera is given to glide before the scene replaces it, which are those of the camera's own fit.</summary>
    private const double GlideSeconds = CameraGlide.FitSeconds;

    /// <summary>Cancels every load.</summary>
    private readonly CancellationTokenSource _all = new();

    /// <summary>The loads that were given up and may still read the pack.</summary>
    private readonly List<Task> _abandoned = [];

    /// <summary>The map's lines, read once for the match.</summary>
    private Task<GroundLineData>? _lines;

    /// <summary>The load that runs, or null.</summary>
    private Task<SceneContent?>? _load;

    /// <summary>Cancels the load that runs.</summary>
    private CancellationTokenSource? _current;

    /// <summary>The seconds that the camera still glides.</summary>
    private double _glideLeft;

    /// <summary>The spinner over the map area while the battle loads, made when the first battle opens.</summary>
    private AgentWars.Godot.Chrome.Progress.MapAreaWork? _work;

    /// <summary>The world map's camera before the glide.</summary>
    private (CameraState Camera, float Shifted)? _saved;

    /// <summary>Whether a load runs.</summary>
    public bool Running => _load is not null;

    /// <summary>The battle that the load is for, or null.</summary>
    public string? BattleId { get; private set; }

    /// <summary>The loads that may still read the elevation pack.</summary>
    /// <remarks>
    /// <para>Purpose: The pack is disposed only after every worker is idle.</para>
    /// <para>When to use: When the match is left.</para>
    /// <para>Expected outcome: A task that completes when they have all ended, or null when none runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task? Workers
    {
        get
        {
            IEnumerable<Task> running = _abandoned;
            if (_load is not null)
            {
                running = running.Append(_load);
            }

            return running.Any() ? Task.WhenAll(running) : null;
        }
    }

    /// <summary>Glides the world map toward the hex and starts the load.</summary>
    /// <remarks>
    /// <para>Purpose: The zoom of a battle's opening.</para>
    /// <para>When to use: When the turn has played and the first view of a battle waits.</para>
    /// <para>Expected outcome: The camera glides, and the load runs on a worker through the engine gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle's first view.</param>
    /// <param name="glide">Whether the camera glides toward the hex, and the scene waits for it.</param>
    public void Begin(BattleView view, bool glide = true)
    {
        BattleId = view.Id;
        _saved = parts.World.Viewpoint.Capture();
        _glideLeft = 0.0;
        if (glide)
        {
            parts.World.GlideToward(view.Hex);
            _glideLeft = GlideSeconds;
        }

        if (_lines is null && parts.PackFolder is { } folder)
        {
            string id = parts.Map.Profile.Id;
            _lines = Task.Run(() => GroundLineData.Load(folder, id));
        }

        var request = new BattleLoadRequest(parts.Map, parts.Loaded.Pack, view, parts.Relief(), parts.PackFolder ?? string.Empty, _lines);
        _current?.Dispose();
        _current = CancellationTokenSource.CreateLinkedTokenSource(_all.Token);
        CancellationToken token = _current.Token;
        _load = Task.Run(() => BattleLoader.Load(request, parts.Gate, token), token);
        if (_work is null)
        {
            _work = new AgentWars.Godot.Chrome.Progress.MapAreaWork { ViewShift = parts.World.ViewShift };
            parts.Parent.AddChild(_work);
        }

        _work.TrackSpinner(true);
    }

    /// <summary>Stops waiting for the glide.</summary>
    /// <remarks>
    /// <para>Purpose: A step that cuts shows the scene as soon as it is loaded.</para>
    /// <para>When to use: While a load that glides runs.</para>
    /// <para>Expected outcome: <see cref="Done"/> waits only for the load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Hurry() => _glideLeft = 0.0;

    /// <summary>Tells whether the glide and the load are both done.</summary>
    /// <remarks>
    /// <para>Purpose: The scene replaces the world map only when nothing waits.</para>
    /// <para>When to use: Each frame while a load runs.</para>
    /// <para>Expected outcome: True when the camera has glided and the worker has finished, with or without content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public bool Done(double delta)
    {
        _glideLeft -= delta;
        _work?.TrackSpinner(_load is { IsCompleted: false });
        return _load is { IsCompleted: true } && _glideLeft <= 0.0;
    }

    /// <summary>Takes the finished load.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the content, and logs a load that failed.</para>
    /// <para>When to use: After <see cref="Done"/> is true.</para>
    /// <para>Expected outcome: The content, or null when the load failed or was cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SceneContent? Finish()
    {
        Task<SceneContent?> load = _load!;
        _load = null;
        _current?.Dispose();
        _current = null;
        BattleId = null;
        _work?.TrackSpinner(false);
        if (load.IsFaulted)
        {
            GameLog.Error(load.Exception!.GetBaseException(), "A battle could not be loaded");
        }

        return load.IsCompletedSuccessfully ? load.Result : null;
    }

    /// <summary>Gives up the load that runs.</summary>
    /// <remarks>
    /// <para>Purpose: The battle ended or was replaced before its scene opened.</para>
    /// <para>When to use: When a notice of the end arrives during the load.</para>
    /// <para>Expected outcome: The load is cancelled and kept in <see cref="Workers"/> until it ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Abandon()
    {
        _current?.Cancel();
        if (_load is not null)
        {
            // The source is freed once the worker has ended, because a worker still reads its token.
            CancellationTokenSource? source = _current;
            _abandoned.Add(_load);
            _ = _load.ContinueWith(_ => source?.Dispose(), TaskScheduler.Default);
        }

        _current = null;
        _load = null;
        BattleId = null;
        _work?.TrackSpinner(false);
    }

    /// <summary>Where the world map's camera stood before the battle, or null when none was saved.</summary>
    /// <remarks>
    /// <para>Purpose: Playback that steps out of a live battle shows the world from there.</para>
    /// <para>When to use: While a battle is open.</para>
    /// <para>Expected outcome: The saved pose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (CameraState Camera, float Shifted)? Saved => _saved;

    /// <summary>Brings back the world map's camera as it was before the glide.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that closes, or that could not be shown, leaves the world map as it found it.</para>
    /// <para>When to use: After the world map is uncovered.</para>
    /// <para>Expected outcome: The camera stands as before. Nothing happens when none was saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void RestoreCamera()
    {
        if (_saved is { } saved)
        {
            parts.World.Viewpoint.Restore(saved);
            _saved = null;
        }
    }

    /// <summary>Cancels every load.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the match must not leave a worker reading a pack that is gone.</para>
    /// <para>When to use: When the match screen leaves the tree.</para>
    /// <para>Expected outcome: No more work starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _all.Cancel();
        _current?.Dispose();
        _all.Dispose();
        _work?.QueueFree();
    }
}
