using System.Text.Json.Nodes;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Godot;

/// <summary>The model calls and saves that run beside a frame-time measurement.</summary>
/// <remarks>
/// <para>Purpose: Shows whether a model call and a full save slow a frame. One loop sends chat requests of about 60 KB to a model server on this machine, one after another. The other stores a new state of a six-seat match, saves a copy of the match file, and pauses for half a second. Both run on the thread pool, and the main thread only reads the counters.</para>
/// <para>When to use: Started by <see cref="MapLaunchActions"/> for the <c>busy=</c> option, and used only by <see cref="MapMeasurement"/>.</para>
/// <para>Expected outcome: <see cref="IsReady"/> turns true once the match and its file exist. After that the counters grow until <see cref="Stop"/> or <see cref="DisposeAsync"/>.</para>
/// <para>Exceptions: None. A failure of the setup is kept in <see cref="Problem"/>, and a failed call or save is counted and logged.</para>
/// </remarks>
public sealed class MapBusyLoad : IAsyncDisposable
{
    /// <summary>The key of every call.</summary>
    /// <remarks>
    /// <para>Purpose: The server on this machine does not check it. This text is a fake that is only for this load, and it never reaches a real service because the address is a loopback address.</para>
    /// <para>When to use: By <see cref="CallLoopAsync"/>.</para>
    /// <para>Expected outcome: A fake key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real";

    /// <summary>The characters of text in each request.</summary>
    /// <remarks>
    /// <para>Purpose: A briefing and its tools come to about this size.</para>
    /// <para>When to use: By <see cref="MakeRequest"/>.</para>
    /// <para>Expected outcome: 60,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RequestCharacters = 60_000;

    /// <summary>The milliseconds between two saves.</summary>
    /// <remarks>
    /// <para>Purpose: Saves come often enough that each measured view holds several.</para>
    /// <para>When to use: By <see cref="SaveLoopAsync"/>.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SavePauseMilliseconds = 500;

    /// <summary>The address of the model server.</summary>
    /// <remarks>
    /// <para>Purpose: Where the calls go.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A loopback address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Uri _address;

    /// <summary>The folder that holds the pack files.</summary>
    /// <remarks>
    /// <para>Purpose: The second map is loaded from it.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly string _packFolder;

    /// <summary>The ID of the map that the match plays on.</summary>
    /// <remarks>
    /// <para>Purpose: The same map as the one on the screen, so the load is as large as the real one.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A map ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly string _mapId;

    /// <summary>The cancellation of both loops.</summary>
    /// <remarks>
    /// <para>Purpose: Aborts a call or a save that is still running when the program quits.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Not cancelled until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>Whether the loops should end after their current round.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the last call and save finish, because an aborted call is logged as an error and the check fails on any error line.</para>
    /// <para>When to use: Set by <see cref="Stop"/> and read by both loops.</para>
    /// <para>Expected outcome: False until the measurement ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile bool _stopRequested;

    /// <summary>The finished calls.</summary>
    /// <remarks>
    /// <para>Purpose: Counted by the call loop and read by the main thread.</para>
    /// <para>When to use: Through <see cref="Counts"/>.</para>
    /// <para>Expected outcome: Grows by one for each call that gave a reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _calls;

    /// <summary>The finished saves.</summary>
    /// <remarks>
    /// <para>Purpose: Counted by the save loop and read by the main thread.</para>
    /// <para>When to use: Through <see cref="Counts"/>.</para>
    /// <para>Expected outcome: Grows by one for each saved copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _saves;

    /// <summary>The calls and saves that failed.</summary>
    /// <remarks>
    /// <para>Purpose: A failure means the load did not do its work, so the numbers cannot be trusted.</para>
    /// <para>When to use: Through <see cref="Counts"/>.</para>
    /// <para>Expected outcome: Zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _failures;

    /// <summary>One when the setup is done.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the main thread see the setup finish without waiting.</para>
    /// <para>When to use: Through <see cref="IsReady"/>.</para>
    /// <para>Expected outcome: Zero until the match and its file exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _ready;

    /// <summary>The reason the setup failed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the measurement why it cannot go on.</para>
    /// <para>When to use: Through <see cref="Problem"/>.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile string? _problem;

    /// <summary>The running load.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the main thread see that it finished, and lets disposal wait for it.</para>
    /// <para>When to use: By <see cref="IsFinished"/> and <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Completed before <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task _running = Task.CompletedTask;

    /// <summary>Creates a load.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the settings until <see cref="Start"/>.</para>
    /// <para>When to use: By <see cref="MapLaunchActions"/>.</para>
    /// <para>Expected outcome: A load that has not started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The loopback address of the model server.</param>
    /// <param name="packFolder">The folder that holds the pack files.</param>
    /// <param name="mapId">The map that the match plays on.</param>
    public MapBusyLoad(Uri address, string packFolder, string mapId)
    {
        _address = address;
        _packFolder = packFolder;
        _mapId = mapId;
    }

    /// <summary>Gets whether the second map, the match and its file exist.</summary>
    /// <remarks>
    /// <para>Purpose: A measurement waits for it, so no view includes the setup.</para>
    /// <para>When to use: Each frame, before the first view.</para>
    /// <para>Expected outcome: False until the setup is done.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsReady => Volatile.Read(ref _ready) == 1;

    /// <summary>Gets the reason the load failed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the measurement with a refusal instead of a hang.</para>
    /// <para>When to use: Each frame, while waiting for <see cref="IsReady"/>.</para>
    /// <para>Expected outcome: Null while all is well.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Problem => _problem;

    /// <summary>Gets whether the load has stopped.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement waits for it after a stop, so the temporary folder is gone before the program quits.</para>
    /// <para>When to use: Each frame, after <see cref="Stop"/>.</para>
    /// <para>Expected outcome: True once both loops ended and the folder is deleted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsFinished => _running.IsCompleted;

    /// <summary>Gets the counters.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement takes one at the start and one at the end of each view.</para>
    /// <para>When to use: At the start and end of a recording.</para>
    /// <para>Expected outcome: The finished calls, the finished saves and the failures so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (long Calls, long Saves, long Failures) Counts =>
        (Interlocked.Read(ref _calls), Interlocked.Read(ref _saves), Interlocked.Read(ref _failures));

    /// <summary>Starts the load on the thread pool.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing of the load continues on the main thread.</para>
    /// <para>When to use: Once, before the first view.</para>
    /// <para>Expected outcome: The setup runs, then both loops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Start()
    {
        GameLog.Debug("Starting the busy load against {0}", _address);
        _running = Task.Run(RunAsync);
    }

    /// <summary>Asks both loops to end after their current round.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the load at the end of a measurement or after a refusal, without aborting a call.</para>
    /// <para>When to use: Before the program quits.</para>
    /// <para>Expected outcome: <see cref="IsFinished"/> turns true within about two seconds, the length of a call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        GameLog.Debug("Stopping the busy load");
        _stopRequested = true;
    }

    /// <summary>Aborts the load if it still runs, and waits for it.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the client, the match file and the temporary folder when the node leaves the tree.</para>
    /// <para>When to use: By <see cref="MapMeasurement"/> on exit.</para>
    /// <para>Expected outcome: Everything is released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        GameLog.Debug("Disposing the busy load");
        await _cancellation.CancelAsync().ConfigureAwait(false);
        await _running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _cancellation.Dispose();
    }

    /// <summary>Makes a request of about 60 KB.</summary>
    /// <remarks>
    /// <para>Purpose: A realistic size for the upload.</para>
    /// <para>When to use: Once, by <see cref="CallLoopAsync"/>.</para>
    /// <para>Expected outcome: One system message and one user message with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChatRequest MakeRequest()
    {
        const string Sentence = "Seat two holds the hex north of the river and sees an enemy column marching on the supply road. ";
        string text = string.Concat(Enumerable.Repeat(Sentence, (RequestCharacters / Sentence.Length) + 1))[..RequestCharacters];
        return new ChatRequest
        {
            Label = "busy",
            Messages = [new JsonObject { ["role"] = "system", ["content"] = "You command one side of a wargame." }, new JsonObject { ["role"] = "user", ["content"] = text }],
        };
    }

    /// <summary>Makes the match that the save loop stores.</summary>
    /// <remarks>
    /// <para>Purpose: A match of up to six AI seats on the measured map, which is the biggest state that a match has today.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A match state, and the map that it belongs to.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A pack of the map is missing or damaged.</exception>
    private (GameMap Map, MatchState State) MakeMatch()
    {
        GameMap map = GameMapLoader.Load(_packFolder, _mapId);
        int seats = Math.Clamp(GameMapLoader.ReadMaxSides(_packFolder, _mapId), 2, 6);
        var request = new NewMatchRequest(
            new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true),
            [.. Enumerable.Repeat(new SeatRequest(SeatKind.Ai), seats)],
            1);
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()));
    }

    /// <summary>Sets up and runs both loops.</summary>
    /// <remarks>
    /// <para>Purpose: The whole load, on a pool thread. Everything it makes is released at the end, and the temporary folder is deleted.</para>
    /// <para>When to use: By <see cref="Start"/>.</para>
    /// <para>Expected outcome: Ends when stopped or cancelled, or when the setup fails and <see cref="Problem"/> says why.</para>
    /// <para>Exceptions: None. A failure is logged and kept.</para>
    /// </remarks>
    private async Task RunAsync()
    {
        string folder = Path.Combine(Path.GetTempPath(), "agentwars-busy-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            (GameMap map, MatchState state) = MakeMatch();
            await using MatchDatabase database = await MatchDatabase.CreateAsync(folder, map, _cancellation.Token).ConfigureAwait(false);
            using var client = new OpenRouterClient(_address);
            Volatile.Write(ref _ready, 1);
            await Task.WhenAll(
                Task.Run(() => CallLoopAsync(client, _cancellation.Token)),
                Task.Run(() => SaveLoopAsync(database, state, Path.Combine(folder, "copy.sqlite"), _cancellation.Token))).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // The measurement ended the load.
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            // Anything uncaught here, such as a missing native SQLite library, would leave the measurement waiting for a load that never gets ready.
            GameLog.Error(problem, "The busy load could not be set up");
            _problem = problem.Message;
        }
        finally
        {
            DeleteFolder(folder);
        }
    }

    /// <summary>Sends requests one after another until stopped.</summary>
    /// <remarks>
    /// <para>Purpose: Loop A. Keeps one model call in flight at all times.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Counts each finished call, and each result that is an error, because the client does not throw for one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="token">The cancellation.</param>
    private async Task CallLoopAsync(OpenRouterClient client, CancellationToken token)
    {
        var model = new SeatModel(new ApiKey(FakeKey), "busy/model", null, ProviderSort.Throughput);
        ChatRequest request = MakeRequest();
        while (!_stopRequested && !token.IsCancellationRequested)
        {
            try
            {
                ChatResult result = await client.SendAsync(model, request, token).ConfigureAwait(false);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                if (result.Completion is null)
                {
                    GameLog.Error(new InvalidOperationException(result.Error), "A busy call failed");
                    Interlocked.Increment(ref _failures);
                }
                else
                {
                    Interlocked.Increment(ref _calls);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Stores and saves the match until stopped.</summary>
    /// <remarks>
    /// <para>Purpose: Loop B. Each round writes the next turn's state, saves a copy of the file, and pauses.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Counts each saved copy and each failure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="database">The match file.</param>
    /// <param name="state">The opening state.</param>
    /// <param name="copyPath">Where the copy goes.</param>
    /// <param name="token">The cancellation.</param>
    private async Task SaveLoopAsync(MatchDatabase database, MatchState state, string copyPath, CancellationToken token)
    {
        int turn = state.TurnNumber;
        try
        {
            while (!_stopRequested && !token.IsCancellationRequested)
            {
                turn++;
                try
                {
                    database.Store(state with { TurnNumber = turn });
                    await database.SaveCopyAsync(copyPath, token).ConfigureAwait(false);
                    Interlocked.Increment(ref _saves);
                }
                catch (MatchStorageException problem)
                {
                    GameLog.Error(problem, "A busy save failed");
                    Interlocked.Increment(ref _failures);
                }

                await Task.Delay(SavePauseMilliseconds, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // The measurement ended the load.
        }
    }

    /// <summary>Deletes the temporary folder.</summary>
    /// <remarks>
    /// <para>Purpose: The load leaves nothing behind.</para>
    /// <para>When to use: At the end of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The folder is gone. A failure is logged and ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder that this load made.</param>
    private static void DeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(problem, "The busy load could not delete {0}", folder);
        }
    }
}
