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

    /// <summary>What the default player does about battles.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test have its human seats fight, or start a battle during planning, without a player of its own.</para>
    /// <para>When to use: In matches with battles.</para>
    /// <para>Expected outcome: Null ignores every offer. It is not used when <see cref="Player"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerOptions? Battles { get; init; }

    /// <summary>Gets the model-led seats of the match and the calls of the first run, or null for scripted commanders only.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the run model-led. The loaded runs swap the calls for the replies that the first run logged.</para>
    /// <para>When to use: For the model-led match tests.</para>
    /// <para>Expected outcome: Every loaded run asks exactly the logged requests from its open point on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelPlay? Models { get; init; }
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
/// <param name="Trace">One line for each write that the loaded run made, to explain a difference.</param>
internal sealed record ResumeOutcome(int Point, int OpenTurn, MatchState Final, IReadOnlyList<string> Differences, int Compared, IReadOnlyList<string> Trace);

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

    /// <summary>The last sequence number of the file after each of the first run's writes.</summary>
    private readonly List<long> _ends = [];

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
        await using var harness = new SessionTestHarness(script.Map, script.SeatCode, script.TurnLimit, script.Seed, prepare: script.Prepare, commanderDeadline: Deadline, detail: detail, models: script.Models);
        MatchState final = await PlayAsync(harness, script, cancellationToken).ConfigureAwait(false);
        var run = new ResumedRun(script, harness.Store.Operations, final);
        run.FinalFile = await run.WriteFileAsync("first", run.Operations, cancellationToken).ConfigureAwait(false);
        long rows = 0;
        foreach (StoredOperation operation in run.Operations)
        {
            // A step is one row for each record and one for its frame. A write of the state alone adds none.
            rows += operation.Step is { } step ? step.Records.Length + (step.WithFrame ? 1 : 0) : 0;
            run._ends.Add(rows);
        }

        if (rows != ResumedFiles.LastSequence(run.FinalFile))
        {
            throw new InvalidOperationException("The rows of the writes do not add up to the sequence of the file.");
        }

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
    public async Task<ResumeOutcome> ResumeAsync(int point, CancellationToken cancellationToken) =>
        (await ResumeFromAsync($"point-{point}", [.. Operations.Take(point + 1)], [], Operations, cancellationToken, DrawsBefore(point)).ConfigureAwait(false)).Outcome(point);

    /// <summary>Tells how much of the first run's file a load from a write already stands behind.</summary>
    /// <remarks>
    /// <para>Purpose: While a turn is planned, the writes hold the planning copy of the match from before the turn's talks and consultations, but the steps beside them already hold what those drew. A load plays the turn's talks and consultations again, so it must be handed the draws of the turn from its opening on, and not only those after the write.</para>
    /// <para>When to use: By <see cref="ResumeAsync"/>.</para>
    /// <para>Expected outcome: The sequence number that ends the last write that opened the turn of a planning copy, or null for any other state, where the whole file up to the write counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The number of the write.</param>
    private long? DrawsBefore(int point)
    {
        MatchState state = Operations[point].State;
        if (state is not { Phase: MatchPhase.Planning, Battle: null })
        {
            return null;
        }

        int opening = Enumerable.Range(0, point + 1).LastOrDefault(index => Operations[index] is { Step.WithFrame: true } operation && operation.State.TurnNumber == state.TurnNumber, -1);
        return opening < 0 ? null : _ends[opening];
    }

    /// <summary>Loads a match, plays on until a later write, loads that file as well, and compares the end.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a file written by a loaded run loads again, which a person does when they save, quit and come back twice.</para>
    /// <para>When to use: Once for the test of two loads.</para>
    /// <para>Expected outcome: The outcome of the second load, compared with the uninterrupted run. The first loaded run is also compared, and its differences are in the outcome.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the first loaded run never wrote a state that the second point accepts.</para>
    /// </remarks>
    /// <param name="firstPoint">The number of the write of the uninterrupted run to load first.</param>
    /// <param name="secondPoint">Chooses the state of the first loaded run's writes to load second. The first state that it accepts is used.</param>
    /// <param name="cancellationToken">Stops the runs.</param>
    public async Task<ResumeOutcome> ResumeTwiceAsync(int firstPoint, Func<MatchState, bool> secondPoint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(secondPoint);
        StoredOperation[] firstPrefix = [.. Operations.Take(firstPoint + 1)];
        LoadedRun first = await ResumeFromAsync("first-load", firstPrefix, [], Operations, cancellationToken).ConfigureAwait(false);
        int later = first.Written.ToList().FindIndex(operation => secondPoint(operation.State));
        if (later < 0)
        {
            throw new InvalidOperationException("The first loaded run never wrote a state that the second load asked for.");
        }

        StoredOperation[] secondPrefix = [.. firstPrefix, .. first.Written.Take(later + 1)];
        LoadedRun second = await ResumeFromAsync("second-load", secondPrefix, first.OpenTurns, first.Written, cancellationToken).ConfigureAwait(false);
        ResumeOutcome outcome = second.Outcome(firstPoint);
        return outcome with { Differences = [.. first.Outcome(firstPoint).Differences.Select(text => "First load: " + text), .. outcome.Differences] };
    }

    /// <summary>Writes a file from the given writes, loads it, plays on, and compares with the uninterrupted run.</summary>
    /// <remarks>
    /// <para>Purpose: The work that every load shares.</para>
    /// <para>When to use: By <see cref="ResumeAsync"/> and <see cref="ResumeTwiceAsync"/>.</para>
    /// <para>Expected outcome: The loaded run's final state, its writes, and the differences.</para>
    /// <para>Exceptions: Whatever the session or a player throws.</para>
    /// </remarks>
    /// <param name="name">The name of the folder of the file.</param>
    /// <param name="prefix">The writes that the file holds.</param>
    /// <param name="earlierLoads">The turns that earlier loads of this file's history opened on.</param>
    /// <param name="replies">The writes of a run that logged the exchanges. A model-led match is answered from the exchanges of its open turn or beat on.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <param name="drawsBefore">The sequence number that the draws of the first run count from, or null to count from the end of the file.</param>
    private async Task<LoadedRun> ResumeFromAsync(string name, IReadOnlyList<StoredOperation> prefix, IReadOnlyList<int> earlierLoads, IReadOnlyList<StoredOperation> replies, CancellationToken cancellationToken, long? drawsBefore = null)
    {
        string file = await WriteFileAsync(name, prefix, cancellationToken).ConfigureAwait(false);
        long last = ResumedFiles.LastSequence(file);
        long lastInFirstFile = drawsBefore ?? last - ResumedFiles.Loads(file);
        var request = new MatchLoadRequest(file, Path.GetDirectoryName(file)!, [], [], _ => Script.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(request, cancellationToken).ConfigureAwait(false);
        var logged = new LoggedDrawSources(ResumedFiles.AgreementLimitDraws(FinalFile!, lastInFirstFile));
        var tracing = new TracingStore(opened.Database);
        ReplayedModelCalls? replayed = Script.Models is null ? null : new ReplayedModelCalls(ReplayedModelCalls.ExchangesFrom(replies, opened.State));
        MatchState final;
        await using (opened.Database.ConfigureAwait(false))
        {
            await using var harness = new SessionTestHarness(Script.Map, Script.SeatCode, Script.TurnLimit, Script.Seed, commanderDeadline: Deadline, isLoaded: true, store: tracing, detail: FullDetail.Over(logged), loaded: opened.State, models: replayed is null ? null : Script.Models! with { Calls = replayed });
            final = await PlayAsync(harness, Script, cancellationToken).ConfigureAwait(false);
        }

        logged.AssertUsedUp();
        int[] openTurns = [.. earlierLoads, opened.State.TurnNumber];
        List<string> differences = [.. replayed?.Problems ?? []];
        if (ResumeDifferences.Compare(Final, final, openTurns) is { } state)
        {
            differences.Add("State: " + state);
        }

        differences.AddRange(ResumeDifferences.CompareTables(_finalTables!, ResumedFiles.Tables(file), openTurns));
        int compared = ResumedFiles.Tables(file).Sum(table => table.Value.Count);
        SortedDictionary<string, List<string>> expectedDraws = ResumedFiles.Draws(FinalFile!, lastInFirstFile);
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

        return new LoadedRun(final, openTurns, differences, compared, tracing.Lines, tracing.Operations);
    }

    /// <summary>Loads every given point, a few at a time, and lists the ones that differ.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the loop of the tests. The loaded runs do not depend on each other, so they run side by side to keep the tests short.</para>
    /// <para>When to use: After <see cref="RecordAsync"/> and the choice of points.</para>
    /// <para>Expected outcome: An empty list when every point ended equal and compared something. Otherwise one text for each point that did not, with its differences and the writes of the loaded run.</para>
    /// <para>Exceptions: Whatever a loaded run throws.</para>
    /// </remarks>
    /// <param name="points">The numbers of the writes to load.</param>
    /// <param name="cancellationToken">Stops the runs.</param>
    public async Task<IReadOnlyList<string>> ResumeAllAsync(IReadOnlyList<int> points, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(points);
        ResumeOutcome[] outcomes = new ResumeOutcome[points.Count];
        var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2), CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, points.Count), options, async (index, token) => outcomes[index] = await ResumeAsync(points[index], token).ConfigureAwait(false)).ConfigureAwait(false);
        return [.. outcomes.Where(outcome => outcome.Differences.Count > 0 || outcome.Compared == 0).Select(outcome =>
            $"Loaded after write {outcome.Point} on turn {outcome.OpenTurn}: {(outcome.Compared == 0 ? "nothing was compared; " : string.Empty)}{string.Join("; ", outcome.Differences)} | loaded run: {string.Join(" / ", outcome.Trace)}")];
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
            players.Add(Task.Run(() => script.Player is { } own ? own(transport, id, linked.Token) : ResumablePlayer.PlayAsync(transport, id, script.Map, linked.Token, script.Battles), linked.Token));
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
    /// <param name="operations">The writes to make, in order.</param>
    /// <param name="cancellationToken">Stops the write.</param>
    private async Task<string> WriteFileAsync(string name, IReadOnlyList<StoredOperation> operations, CancellationToken cancellationToken)
    {
        string folder = Path.Combine(_folder.Path, name);
        Directory.CreateDirectory(folder);
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, Script.Map, cancellationToken).ConfigureAwait(false);
        await using (database.ConfigureAwait(false))
        {
            foreach (StoredOperation operation in operations)
            {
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

/// <summary>What one loaded run left.</summary>
/// <remarks>
/// <para>Purpose: Carries the result of a load to the outcome, and the writes of the run to a second load.</para>
/// <para>When to use: Returned by the private load of <see cref="ResumedRun"/>.</para>
/// <para>Expected outcome: The final state, the turns that loads opened on, the differences, how much was compared, and what the run wrote.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Final">The final state of the loaded run.</param>
/// <param name="OpenTurns">The turn that each load of the file's history opened on.</param>
/// <param name="Differences">The differences that are not allowed.</param>
/// <param name="Compared">How much was compared.</param>
/// <param name="Trace">A line for each write.</param>
/// <param name="Written">The writes of the run.</param>
internal sealed record LoadedRun(MatchState Final, IReadOnlyList<int> OpenTurns, IReadOnlyList<string> Differences, int Compared, IReadOnlyList<string> Trace, IReadOnlyList<StoredOperation> Written)
{
    /// <summary>Makes the outcome that a test reads.</summary>
    /// <remarks>
    /// <para>Purpose: Names the point and the last load's turn.</para>
    /// <para>When to use: By <see cref="ResumedRun"/>.</para>
    /// <para>Expected outcome: The outcome of the run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The number of the write of the uninterrupted run that the first load stopped at.</param>
    public ResumeOutcome Outcome(int point) => new(point, OpenTurns[^1], Final, Differences, Compared, Trace);
}
