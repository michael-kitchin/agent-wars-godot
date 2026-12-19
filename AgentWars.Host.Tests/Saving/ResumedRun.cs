using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Saving;

/// <summary>What a match is, for a run that is played once and then loaded from saved moments.</summary>
/// <remarks>
/// <para>Purpose: Holds the match's map, seats, length and opening, and the play of its human seats, so the uninterrupted run and every loaded run start from the same things.</para>
/// <para>When to use: Made by a test and given to <see cref="ResumedRun.RecordAsync"/>.</para>
/// <para>Expected outcome: Nothing is run by the script itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map.</param>
/// <param name="SeatCode">One letter for each seat: H for human, A for AI.</param>
/// <param name="TurnLimit">The number of turns to play.</param>
internal sealed record RunScript(GameMap Map, string SeatCode, int TurnLimit)
{
    /// <summary>The seed of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the opening and the dice.</para>
    /// <para>When to use: Leave it at 1 unless a test needs another opening.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public uint Seed { get; init; } = 1;

    /// <summary>Changes the opening state before the first run starts.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test credits, units or battle options of its own.</para>
    /// <para>When to use: When the opening is not enough. Loaded runs never use it, because they start from a file.</para>
    /// <para>Expected outcome: Null leaves the opening alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<MatchState, MatchState>? Prepare { get; init; }

    /// <summary>The play of one human seat, or null for <see cref="ResumablePlayer"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test give its own orders. The play must be a fixed function of what the seat receives.</para>
    /// <para>When to use: When the match has a battle or other play that the default player does not give.</para>
    /// <para>Expected outcome: Called once for each human seat, for the uninterrupted run and for every loaded one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<ITransport<ClientMessage, HostMessage>, SeatId, CancellationToken, Task>? Player { get; init; }
}

/// <summary>The result of one loaded run.</summary>
/// <remarks>
/// <para>Purpose: Names the point that was loaded and what differed from the uninterrupted run.</para>
/// <para>When to use: Returned by <see cref="ResumedRun.ResumeAsync"/>.</para>
/// <para>Expected outcome: <paramref name="Differences"/> is empty when the loaded run ended as the uninterrupted one did.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Point">The number of the write that the file stopped at.</param>
/// <param name="OpenTurn">The turn that the load opened on.</param>
/// <param name="Final">The final state of the loaded run.</param>
/// <param name="Differences">Every difference that is not allowed, as text.</param>
/// <param name="Compared">How much was compared: table rows plus random draws. A test asserts that it is not zero, so that a check of nothing cannot pass.</param>
internal sealed record ResumeOutcome(int Point, int OpenTurn, MatchState Final, IReadOnlyList<string> Differences, int Compared);

/// <summary>A match that is played once, and then loaded again from any of its saved moments.</summary>
/// <remarks>
/// <para>Purpose: Proves that from the open turn or beat of any saved state, the same players and the same random numbers give exactly the same final state. It keeps every write of the first run in order, writes the file as it stood after a chosen write, loads it, plays on with new players, and compares the final states, the tables of both files and the random draws from that moment on.</para>
/// <para>When to use: In the tests of loading. Make one with <see cref="RecordAsync"/>, then call <see cref="ResumeAsync"/> for each point.</para>
/// <para>Expected outcome: Each loaded run ends equal to the first one, apart from <see cref="ResumeDifferences.Allowed"/>.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when a loaded run asks for a game seed, or leaves logged draws unused.</para>
/// </remarks>
internal sealed class ResumedRun : IDisposable
{
    /// <summary>The longest that a commander may take, which is long enough that a deadline never changes a result.</summary>
    /// <remarks>
    /// <para>Purpose: A commander that is late is replaced, which changes the match, so a run in these tests must never be late.</para>
    /// <para>When to use: As the commander deadline of every harness here.</para>
    /// <para>Expected outcome: Five minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(5);

    /// <summary>Holds the files of this run.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every file out of the repository and deletes them after the test.</para>
    /// <para>When to use: Disposed with the run.</para>
    /// <para>Expected outcome: One folder, with a sub-folder for each loaded run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TemporaryFolder _folder = new();

    /// <summary>Makes a run from what the first match left.</summary>
    /// <remarks>
    /// <para>Purpose: Only <see cref="RecordAsync"/> makes one.</para>
    /// <para>When to use: By <see cref="RecordAsync"/>.</para>
    /// <para>Expected outcome: A run that holds the script, the writes and the final state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The match.</param>
    /// <param name="operations">Every write of the first run.</param>
    /// <param name="final">The final state of the first run.</param>
    private ResumedRun(RunScript script, IReadOnlyList<StoredOperation> operations, MatchState final)
    {
        Script = script;
        Operations = operations;
        Final = final;
    }

    /// <summary>The match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a loaded run use the same map and players.</para>
    /// <para>When to use: Read by the tests.</para>
    /// <para>Expected outcome: The script that was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RunScript Script { get; }

    /// <summary>Every write of the first run, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Each write is a saved moment that can be loaded.</para>
    /// <para>When to use: Read by the tests to choose points.</para>
    /// <para>Expected outcome: Steps and loose stores in the order that they were made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<StoredOperation> Operations { get; }

    /// <summary>The final state of the first run.</summary>
    /// <remarks>
    /// <para>Purpose: What every loaded run must reach.</para>
    /// <para>When to use: Read by the tests.</para>
    /// <para>Expected outcome: The state that the session returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState Final { get; }

    /// <summary>The file of the first run, written from its operations, or null before it is needed.</summary>
    /// <remarks>
    /// <para>Purpose: The tables and draws that a loaded run is compared with.</para>
    /// <para>When to use: Read by <see cref="ResumeAsync"/>.</para>
    /// <para>Expected outcome: Set after <see cref="RecordAsync"/> wrote every operation into a file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FinalFile { get; private set; }

    /// <summary>The tables of <see cref="FinalFile"/>, read once.</summary>
    /// <remarks>
    /// <para>Purpose: Every loaded run compares with the same tables, so they are read once.</para>
    /// <para>When to use: Read by <see cref="ResumeAsync"/>.</para>
    /// <para>Expected outcome: Set with <see cref="FinalFile"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SortedDictionary<string, List<string>>? _finalTables;

    /// <summary>Plays the match once, with no load.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the uninterrupted run that every loaded run is compared with, and keeps its writes and its random draws.</para>
    /// <para>When to use: Once for each match of a test.</para>
    /// <para>Expected outcome: A run with all its operations, its final state and its file.</para>
    /// <para>Exceptions: Whatever the session or a player throws.</para>
    /// </remarks>
    /// <param name="script">The match.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    public static async Task<ResumedRun> RecordAsync(RunScript script, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(script);
        FullDetail detail = FullDetail.Over(new SeededRandomSources());
        await using var harness = new SessionTestHarness(script.Map, script.SeatCode, script.TurnLimit, script.Seed, prepare: script.Prepare, commanderDeadline: Deadline, detail: detail);
        MatchState final = await PlayAsync(harness, script, cancellationToken).ConfigureAwait(false);
        var run = new ResumedRun(script, harness.Store.Operations, final);
        run.FinalFile = await run.WriteFileAsync("first", run.Operations.Count - 1, cancellationToken).ConfigureAwait(false);
        run._finalTables = ResumedFiles.Tables(run.FinalFile);
        return run;
    }

    /// <summary>Loads the file as it stood after a write, plays on, and compares.</summary>
    /// <remarks>
    /// <para>Purpose: One loaded run. The new human players start from what the file holds, the commanders plan the open turn or beat afresh, and agreement limits draw the numbers that the first run drew from that moment on.</para>
    /// <para>When to use: Once for each point.</para>
    /// <para>Expected outcome: The outcome lists every difference that is not in <see cref="ResumeDifferences.Allowed"/>.</para>
    /// <para>Exceptions: Whatever the session or a player throws.</para>
    /// </remarks>
    /// <param name="point">The number of the write to stop at, counting from 0.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    public async Task<ResumeOutcome> ResumeAsync(int point, CancellationToken cancellationToken)
    {
        string file = await WriteFileAsync($"point-{point}", point, cancellationToken).ConfigureAwait(false);
        long last = ResumedFiles.LastSequence(file);
        var request = new MatchLoadRequest(file, Path.GetDirectoryName(file)!, [], [], _ => Script.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(request, cancellationToken).ConfigureAwait(false);
        var logged = new LoggedDrawSources(ResumedFiles.AgreementLimitDraws(FinalFile!, last));
        MatchState final;
        await using (opened.Database.ConfigureAwait(false))
        {
            await using var harness = new SessionTestHarness(Script.Map, Script.SeatCode, Script.TurnLimit, Script.Seed, prepare: _ => opened.State, commanderDeadline: Deadline, isLoaded: true, store: opened.Database, detail: FullDetail.Over(logged));
            final = await PlayAsync(harness, Script, cancellationToken).ConfigureAwait(false);
        }

        logged.AssertUsedUp();
        int openTurn = opened.State.TurnNumber;
        List<string> differences = [];
        if (ResumeDifferences.Compare(Final, final, openTurn) is { } state)
        {
            differences.Add("State: " + state);
        }

        differences.AddRange(ResumeDifferences.CompareTables(_finalTables!, ResumedFiles.Tables(file), openTurn));
        int compared = ResumedFiles.Tables(file).Sum(table => table.Value.Count);
        SortedDictionary<string, List<string>> expectedDraws = ResumedFiles.Draws(FinalFile!, last);
        SortedDictionary<string, List<string>> actualDraws = ResumedFiles.Draws(file, last);
        foreach (string stream in expectedDraws.Keys.Union(actualDraws.Keys).Order(StringComparer.Ordinal))
        {
            List<string> left = expectedDraws.GetValueOrDefault(stream) ?? [];
            List<string> right = actualDraws.GetValueOrDefault(stream) ?? [];
            compared += left.Count;
            if (!left.SequenceEqual(right, StringComparer.Ordinal))
            {
                differences.Add($"Draws of {stream}: {left.Count} in the first run, {right.Count} after the load");
            }
        }

        return new ResumeOutcome(point, openTurn, final, differences, compared);
    }

    /// <summary>Lists the writes that begin a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the points of "every turn opening".</para>
    /// <para>When to use: By the tests that load at each turn.</para>
    /// <para>Expected outcome: The number of the first write of each turn that is in planning with no battle, for the turns that the run plays. The opening of the turn after the last one is where the run stopped, so it is not a point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<int> TurnOpenings() =>
        [.. Enumerable.Range(0, Operations.Count)
            .Where(index => Operations[index].State is { Phase: MatchPhase.Planning, Battle: null } state && state.TurnNumber <= Script.TurnLimit && Operations.Take(index).All(before => before.State.TurnNumber != state.TurnNumber))];

    /// <summary>Lists every write that left a state that can be loaded and played on.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the points of "every stored state".</para>
    /// <para>When to use: By the tests that load at each write.</para>
    /// <para>Expected outcome: The number of each write whose state is of a turn that the run plays. The state where the run stopped is not one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<int> StoredStates() =>
        [.. Enumerable.Range(0, Operations.Count).Where(index => Operations[index].State.TurnNumber <= Script.TurnLimit)];

    /// <summary>Deletes the files.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: When the test ends.</para>
    /// <para>Expected outcome: The folder is removed when no handle holds a file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _folder.Dispose();

    /// <summary>Plays a harness to its end with the script's human seats.</summary>
    /// <remarks>
    /// <para>Purpose: Starts one player for each human seat and waits for the match and the players.</para>
    /// <para>When to use: By <see cref="RecordAsync"/> and <see cref="ResumeAsync"/>.</para>
    /// <para>Expected outcome: The final state that the session returned, after every player saw the end.</para>
    /// <para>Exceptions: Whatever the session or a player throws.</para>
    /// </remarks>
    /// <param name="harness">The running session.</param>
    /// <param name="script">The match.</param>
    /// <param name="cancellationToken">Stops the players.</param>
    private static async Task<MatchState> PlayAsync(SessionTestHarness harness, RunScript script, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(harness.Token, cancellationToken);
        List<Task> players = [];
        foreach (Seat seat in harness.Seats.Seats.Where(seat => seat.Kind == SeatKind.Human))
        {
            ITransport<ClientMessage, HostMessage> transport = await harness.ConnectAsync().ConfigureAwait(false);
            SeatId id = seat.Id;
            players.Add(Task.Run(() => script.Player is { } own ? own(transport, id, linked.Token) : ResumablePlayer.PlayAsync(transport, id, script.Map, linked.Token), linked.Token));
        }

        MatchState final = await harness.Running.ConfigureAwait(false);
        await Task.WhenAll(players).ConfigureAwait(false);
        return final;
    }

    /// <summary>Writes a match file from the first operations of the first run.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the file as a real run would have left it if it had stopped after that write.</para>
    /// <para>When to use: By <see cref="RecordAsync"/> for the whole run and by <see cref="ResumeAsync"/> for a point.</para>
    /// <para>Expected outcome: A closed file in a folder of its own, holding the operations up to and including the last one.</para>
    /// <para>Exceptions: Whatever the database throws.</para>
    /// </remarks>
    /// <param name="name">The name of the folder.</param>
    /// <param name="last">The number of the last operation to write.</param>
    /// <param name="cancellationToken">Stops the write.</param>
    private async Task<string> WriteFileAsync(string name, int last, CancellationToken cancellationToken)
    {
        string folder = Path.Combine(_folder.Path, name);
        Directory.CreateDirectory(folder);
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, Script.Map, cancellationToken).ConfigureAwait(false);
        await using (database.ConfigureAwait(false))
        {
            for (int index = 0; index <= last; index++)
            {
                StoredOperation operation = Operations[index];
                if (operation.Step is { } step)
                {
                    database.Append(step);
                }
                else
                {
                    database.Store(operation.State);
                }

                await database.WaitForRoomAsync(cancellationToken).ConfigureAwait(false);
            }

            await database.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        return database.FilePath;
    }
}
