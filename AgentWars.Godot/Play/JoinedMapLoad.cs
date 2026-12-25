using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;

namespace AgentWars.Godot.Play;

/// <summary>Loads the map of a joined match on a worker.</summary>
/// <remarks>
/// <para>Purpose: A solo start loads its map with <see cref="BackgroundLoad{T}"/>, and so does a joined one. The connection goes on answering pings meanwhile, because its own reading thread does that, and no worker touches a node.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/>.</para>
/// <para>Expected outcome: A started match whose session is the joined one, or a failure with a sentence that names no path.</para>
/// <para>Exceptions: None from the members.</para>
/// </remarks>
internal sealed class JoinedMapLoad
{
    /// <summary>The running load.</summary>
    private readonly BackgroundLoad<Started> _load = new(started => started.Loaded.Pack.Dispose());

    /// <summary>Tells whether a load runs.</summary>
    /// <remarks>
    /// <para>Purpose: The flow polls only while one runs.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True from <see cref="Begin"/> until the result is taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRunning => _load.IsRunning;

    /// <summary>Starts the load.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the map's packs and builds its content off the main thread.</para>
    /// <para>When to use: When the start or the first view of a running match has been read.</para>
    /// <para>Expected outcome: A worker loads the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packs">The folder of the packs.</param>
    /// <param name="options">The launch options with the map's ID.</param>
    /// <param name="session">The joined session.</param>
    /// <param name="gate">The gate for engine calls.</param>
    public void Begin(string packs, MapLaunchOptions options, SeatRequestSession session, EngineGate gate) =>
        _load.Begin(LoadSteps.ReadingMapData, (token, step) => Task.FromResult(Load(packs, options, session, gate, step, token)));

    /// <summary>Copies the step to the loading screen and takes the result when it is there.</summary>
    /// <remarks>
    /// <para>Purpose: The loading screen shows what the worker does.</para>
    /// <para>When to use: Each frame while a load runs.</para>
    /// <para>Expected outcome: The finished load, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">The loading screen.</param>
    public Task<Started>? Poll(LoadingScreen loading)
    {
        ArgumentNullException.ThrowIfNull(loading);
        loading.SetStep(_load.Step);
        return _load.Poll();
    }

    /// <summary>Cancels the load and frees its result when it comes.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving while the map loads.</para>
    /// <para>When to use: When the player leaves or the window closes.</para>
    /// <para>Expected outcome: The map's pack is disposed when the worker finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Cancel() => _load.Cancel();

    /// <summary>Loads the map.</summary>
    /// <remarks>
    /// <para>Purpose: A map that is not installed here becomes a sentence on the loading screen.</para>
    /// <para>When to use: On the thread pool.</para>
    /// <para>Expected outcome: The started match, or an exception that names no path.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map cannot be loaded here.</para>
    /// </remarks>
    /// <param name="packs">The folder of the packs.</param>
    /// <param name="options">The launch options with the map's ID.</param>
    /// <param name="session">The joined session.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="step">Reports the step.</param>
    /// <param name="token">Cancels the load.</param>
    private static Started Load(string packs, MapLaunchOptions options, SeatRequestSession session, EngineGate gate, Action<string> step, CancellationToken token)
    {
        try
        {
            LoadedMap loaded = MapLoader.Load(packs, options, gate, token, proof: false, step: step) ?? throw new OperationCanceledException(token);
            return new Started(loaded, session, gate);
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not OutOfMemoryException)
        {
            // The loader's own text names its pack folder, so only the type is logged.
            GameLog.Error(new InvalidOperationException("The map of the match could not be loaded"), "The map of a joined match could not be loaded ({0})", exception.GetType().Name);
            throw new InvalidOperationException("The map of this match could not be loaded on this computer. Its pack may be missing.");
        }
    }
}
