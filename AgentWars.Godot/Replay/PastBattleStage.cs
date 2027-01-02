using AgentWars.Core.Logging;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Replay;

/// <summary>Shows past beats of battles on their own scene, over the world map.</summary>
/// <remarks>
/// <para>Purpose: Playback shows a recorded battle in the same way over a running match, a finished one and a recording. It holds at most one scene, which it makes on a worker, and shares nothing of a live battle.</para>
/// <para>When to use: One for each playback screen. Its owner calls <see cref="Advance"/> each frame and <see cref="Close"/> when it leaves the tree, and names <see cref="Workers"/> before it disposes the elevation pack.</para>
/// <para>Expected outcome: The scene of the newest request is on screen. An older request that still loads is given up and never shown.</para>
/// <para>Exceptions: None; a scene that cannot be made faults the request's task, and what was on screen stays.</para>
/// </remarks>
/// <param name="parts">What the stage works with.</param>
internal sealed class PastBattleStage(PastBattleStageParts parts) : IDisposable
{
    /// <summary>The load of a scene.</summary>
    private readonly BattleLoading _loading = new(parts.Loading);

    /// <summary>The beat that plays.</summary>
    private readonly BattlePlayer _player = new(parts.Chrome.Chips);

    /// <summary>What goes around the scene.</summary>
    private readonly PastBattleDressing _dressing = new(parts);

    /// <summary>The scene on screen, or null.</summary>
    private BattleMap? _map;

    /// <summary>The ID of the battle that the scene shows.</summary>
    private string? _held;

    /// <summary>The units of the board that was drawn last, or null before the first.</summary>
    private BattleUnitBoard? _board;

    /// <summary>The world around the beat on screen.</summary>
    private StageWorld? _world;

    /// <summary>The request that waits for its scene, or null.</summary>
    private (BattleFrame Frame, StageWorld World, TaskCompletionSource Done, Action<BattleMap>? Taking)? _pending;

    /// <summary>The world map's view before the first battle covered it.</summary>
    private (CameraState Camera, float Shifted)? _saved;

    /// <summary>The view that the camera still glides back to.</summary>
    private (CameraState Camera, float Shifted)? _returning;

    /// <summary>The seconds that the glide back still runs.</summary>
    private double _glideLeft;

    /// <summary>Whether <see cref="Close"/> has run.</summary>
    private bool _closed;

    /// <summary>Gets the ID of the battle on screen, or null on the world map.</summary>
    public string? Battle => _map is null ? null : _held;

    /// <summary>Gets whether a scene is on screen or on its way there.</summary>
    public bool Covers => _map is not null || _loading.Running;

    /// <summary>Gets whether a scene loads, a beat plays or the camera glides back.</summary>
    public bool IsWorking => _pending is not null || _player.Playing || _glideLeft > 0.0;

    /// <summary>Gets the loads that may still read the elevation pack.</summary>
    /// <remarks>
    /// <para>Purpose: The pack is disposed only after every worker is idle.</para>
    /// <para>When to use: By the owner that disposes the pack.</para>
    /// <para>Expected outcome: A task that ends with them all, or null when none runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task? Workers => _loading.Workers;

    /// <summary>Shows a past beat, with no dice.</summary>
    /// <remarks>
    /// <para>Purpose: A beat of the battle on screen only draws its board. Another battle loads its scene first, and the scene on screen stays until it is ready.</para>
    /// <para>When to use: For each step that is a beat. A newer request takes over from an older one.</para>
    /// <para>Expected outcome: A task that completes when the beat is drawn. It is canceled when a newer request came first.</para>
    /// <para>Exceptions: The task faults with <see cref="InvalidOperationException"/> when the scene cannot be made. With no scene on screen, the world map is then as it was.</para>
    /// </remarks>
    /// <param name="frame">The beat.</param>
    /// <param name="world">The world around it.</param>
    /// <param name="entry">Whether the camera glides toward a new battle.</param>
    /// <param name="taking">Called with a new scene just before it takes the screen, or null. It is not called for the scene that is on screen.</param>
    public Task ShowAsync(BattleFrame frame, StageWorld world, StageEntry entry, Action<BattleMap>? taking = null)
    {
        if (_closed)
        {
            return Task.FromCanceled(new CancellationToken(true));
        }

        DropPending();
        _player.Stop();
        string battle = frame.View.Id;
        if (_map is not null && string.Equals(_held, battle, StringComparison.Ordinal))
        {
            _loading.Abandon();
            _world = world;
            Draw(frame.View);
            return Task.CompletedTask;
        }

        var done = new TaskCompletionSource();
        _pending = (frame, world, done, taking);
        if (_loading.Running && string.Equals(_loading.BattleId, battle, StringComparison.Ordinal))
        {
            if (entry == StageEntry.Cut)
            {
                _loading.Hurry();
            }

            return done.Task;
        }

        _loading.Abandon();
        // A glide back that still runs must not become the view to go back to.
        _saved ??= _returning ?? parts.Loading.World.Viewpoint.Capture();
        _returning = null;
        _glideLeft = 0.0;
        _loading.Begin(frame.View, entry == StageEntry.Glide);
        return done.Task;
    }

    /// <summary>Plays the beat that led into a beat of the battle on screen, then draws it.</summary>
    /// <remarks>
    /// <para>Purpose: The dice and movement between two recorded beats.</para>
    /// <para>When to use: While playback plays, for the next beat of <see cref="Battle"/>.</para>
    /// <para>Expected outcome: <see cref="IsWorking"/> is true until the beat has played. Without the beat before, the view is drawn at once. Nothing happens for another battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The beat.</param>
    /// <param name="world">The world around it.</param>
    public void Play(BattleFrame frame, StageWorld world)
    {
        if (_map is null || !string.Equals(_held, frame.View.Id, StringComparison.Ordinal))
        {
            return;
        }

        _world = world;
        if (frame is { Before: { } before, Playback: { } playback })
        {
            Animate(before, frame.View, playback, frame.View.Beat - 1);
        }
        else
        {
            Draw(frame.View);
        }
    }

    /// <summary>Plays the last beat of the battle on screen, which has no recorded picture after it.</summary>
    /// <remarks>
    /// <para>Purpose: Play shows it before it moves on.</para>
    /// <para>When to use: While playback plays, on the way to the step after the battle.</para>
    /// <para>Expected outcome: The scene ends on the board that follows the last beat. Nothing happens for another battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="end">The last beat.</param>
    public void PlayEnd(BattleEndFrame end)
    {
        if (_map is null || !string.Equals(_held, end.View.Id, StringComparison.Ordinal))
        {
            return;
        }

        // No beat followed, so the header keeps the number of the last one, which is also the number of the step.
        BattleView after = BattleOutcome.After(end.View, end.Playback, end.EndReason) with { Beat = end.View.Beat };
        Animate(end.View, after, end.Playback, end.View.Beat);
    }

    /// <summary>Takes the battle off the screen and brings the world map back.</summary>
    /// <remarks>
    /// <para>Purpose: A step on the world map, another battle and the end of playback leave.</para>
    /// <para>When to use: Any time. A load that runs is given up.</para>
    /// <para>Expected outcome: The camera glides or cuts back to where it was before the first battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">Whether the camera glides back.</param>
    public void Leave(StageEntry entry)
    {
        DropPending();
        _loading.Abandon();
        _player.Stop();
        MatchMap world = parts.Loading.World;
        if (_map is not null)
        {
            if (entry == StageEntry.Glide && _map.View is { } view)
            {
                world.GlideToward(view.Hex);
                world.Rig.Settle();
            }

            Free();
        }

        // When the whole program closes, the world map's camera has left the tree before this runs, and nobody will see it again.
        if (!world.IsInsideTree())
        {
            _saved = null;
            _returning = null;
            _glideLeft = 0.0;
            return;
        }

        if (_saved is { } saved)
        {
            if (entry == StageEntry.Glide)
            {
                world.Viewpoint.GlideBack(saved);
                _returning = saved;
                _glideLeft = MotionSeconds;
            }
            else
            {
                world.Viewpoint.Restore(saved);
            }

            _saved = null;
        }
        else if (entry == StageEntry.Cut && _returning is { } returning)
        {
            world.Viewpoint.Restore(returning);
            _returning = null;
            _glideLeft = 0.0;
        }
    }

    /// <summary>Moves the load, the beat and the glide on.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing here runs by itself.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A loaded scene takes the screen, and a played beat ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Advance(double delta)
    {
        if (_glideLeft > 0.0)
        {
            _glideLeft -= delta;
            if (_glideLeft <= 0.0)
            {
                _returning = null;
            }
        }

        if (_loading.Running && _loading.Done(delta))
        {
            Open(_loading.Finish());
        }

        _player.Advance(delta);
    }

    /// <summary>Ends the stage.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the screen must not leave a worker's way back to it, nor a handler on the player's settings.</para>
    /// <para>When to use: From the owner's exit from the tree. Playback that only closes calls <see cref="Leave"/>.</para>
    /// <para>Expected outcome: No more work starts. The scene is freed once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        DropPending();
        _loading.Abandon();
        _loading.Dispose();
        _player.Stop();
        _dressing.Dispose();
        if (_map is not null && global::Godot.GodotObject.IsInstanceValid(_map))
        {
            _map.QueueFree();
        }

        _map = null;
    }

    /// <summary>The same as <see cref="Close"/>.</summary>
    public void Dispose() => Close();

    /// <summary>The seconds of the glide back, which are those of the camera's own fit.</summary>
    private static double MotionSeconds => Chrome.MotionSetting.Reduced ? 0.0 : CameraGlide.FitSeconds;

    /// <summary>Gives up the request that waits.</summary>
    private void DropPending()
    {
        _pending?.Done.TrySetCanceled();
        _pending = null;
    }

    /// <summary>Puts a loaded scene on screen in place of the one that is there.</summary>
    private void Open(SceneContent? content)
    {
        if (_pending is not { } pending)
        {
            return;
        }

        _pending = null;
        BattleMap? map = null;
        try
        {
            if (content is null)
            {
                throw new InvalidOperationException("The battle scene was not made.");
            }

            map = new BattleMap { Name = "PastBattle" };
            parts.Loading.Parent.AddChild(map);
            map.Build(content, parts.Loading.World.Bands, 0.0);
            pending.Taking?.Invoke(map);
            Free();
            _map = map;
            _held = pending.Frame.View.Id;
            _world = pending.World;
            _dressing.Enter(map);
            Draw(pending.Frame.View);
            pending.Done.TrySetResult();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "A past battle could not be shown");
            if (ReferenceEquals(_map, map))
            {
                Free();
            }
            else
            {
                map?.QueueFree();
            }

            if (_map is null && _saved is { } saved)
            {
                parts.Loading.World.Viewpoint.Restore(saved);
                _saved = null;
            }

            pending.Done.TrySetException(new InvalidOperationException("The battle scene could not be shown.", exception));
        }
    }

    /// <summary>Takes the scene off the screen and frees it.</summary>
    private void Free()
    {
        if (_map is null)
        {
            return;
        }

        _dressing.Leave();
        _map.QueueFree();
        _map = null;
        _held = null;
        _board = null;
    }

    /// <summary>Draws a view on the scene, and frames the units when Follow units is on.</summary>
    private void Draw(BattleView view)
    {
        BattleUnitBoard board = BoardOf(view);
        _map!.Show(board, view);
        _board = board;
        _dressing.Show(_map, view, _world!, false);
        if (ReplayFollow.On)
        {
            _map.FitUnits(board);
        }
    }

    /// <summary>Fits the camera to the units of the beat on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Follow units fits at once when the player turns it on.</para>
    /// <para>When to use: While a battle covers the map.</para>
    /// <para>Expected outcome: The battle's camera glides to its units. Nothing happens while the first scene loads or a beat plays, because the next picture fits by itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void FitUnits()
    {
        if (_map is not null && _board is not null && !_player.Playing)
        {
            _map.FitUnits(_board);
        }
    }

    /// <summary>Plays from one view to the next.</summary>
    private void Animate(BattleView before, BattleView after, AgentWars.Core.Battles.Beats.BeatPlayback playback, int beat)
    {
        _player.Stop();
        BattleUnitBoard start = BoardOf(before);
        _map!.Show(start, before);
        _dressing.Show(_map, before, _world!, true);
        _player.Start(_map, start, BoardOf(after), playback, beat, () => Draw(after));
    }

    /// <summary>Makes the units of a view, as the viewer sees them.</summary>
    private BattleUnitBoard BoardOf(BattleView view)
    {
        StageSeats seats = parts.Seats();
        return BattleUnitBoard.Create(view, seats.Viewer, seats.AiSeats, seats.Observing, BattleUnitOrigins.Of(_world!.View, _world.Births), _world.View.Settings);
    }
}
