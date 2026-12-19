using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Plays short local matches with many seats, to prove that they complete.</summary>
/// <remarks>
/// <para>Purpose: Guards the seat counts that the matrix tool plays for longer: two to six human seats, five and six scripted sides, and the end of a match by its own victory rule.</para>
/// <para>When to use: Runs with the host tests. The long matrix is <c>tools/play_matrix.py</c>.</para>
/// <para>Expected outcome: Every match plays the turns asked for, and no match makes a model request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ManySeatRunTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A key that is not real, which a match of humans only must never use.</summary>
    /// <remarks>
    /// <para>Purpose: Without a key in the options, the test of "no request" could not fail.</para>
    /// <para>When to use: As the key of the options.</para>
    /// <para>Expected outcome: The string <c>test-key-not-real</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real";

    /// <summary>Builds the options of a short local match.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup of the run tests, with a key and a model server's address so that a model call would reach the server.</para>
    /// <para>When to use: At the start of each run test.</para>
    /// <para>Expected outcome: Local options for three turns with scripted commanders, and no model named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map ID.</param>
    /// <param name="kind">The kind of every seat.</param>
    /// <param name="seats">The number of seats.</param>
    /// <param name="folder">The folder that receives the match file.</param>
    /// <param name="server">The model server that must stay unused.</param>
    private static RunnerOptions Options(string map, SeatKind kind, int seats, string folder, ScriptedModelServer server) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [.. Enumerable.Repeat(kind, seats)],
        Turns = 3,
        Seed = 1,
        MapId = map,
        MatchesFolder = folder,
        LogLevel = LogLevel.Info,
        AiKey = new AgentWars.Core.ModelCalls.ApiKey(FakeKey),
        ModelServiceAddress = server.Address,
        EnvironmentReader = _ => null,
    };

    /// <summary>Two to six human seats play three turns on a region, and six on the global map, without a model call.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that matches of humans only complete at every seat count, and that a key in the options alone never starts a model call.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each match ends after 3 turns and the model server received no request at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map ID.</param>
    /// <param name="seats">The number of human seats.</param>
    [Theory]
    [InlineData("southern_europe", 2)]
    [InlineData("southern_europe", 3)]
    [InlineData("southern_europe", 4)]
    [InlineData("southern_europe", 5)]
    [InlineData("southern_europe", 6)]
    [InlineData("global", 6)]
    public async Task HumansOnlyFinishWithoutAModelCall(string map, int seats)
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();

        int turns = await MatchRunner.RunAsync(Options(map, SeatKind.Human, seats, folder.Path, server), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Empty(server.Requests);
    }

    /// <summary>Five and six scripted sides play three turns on a region, and six on the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the largest matches between scripted commanders complete.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each match ends after 3 turns and the model server received no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map ID.</param>
    /// <param name="seats">The number of AI seats.</param>
    [Theory]
    [InlineData("southern_europe", 5)]
    [InlineData("southern_europe", 6)]
    [InlineData("global", 6)]
    public async Task ScriptedSidesFinish(string map, int seats)
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();

        int turns = await MatchRunner.RunAsync(Options(map, SeatKind.Ai, seats, folder.Path, server), TestContext.Current.CancellationToken);

        Assert.Equal(3, turns);
        Assert.Empty(server.Requests);
    }

    /// <summary>An AI-only match with a turn limit ends by its victory rule, with every side's place.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a match that the run limit would let go on ends by its own rule, as the matrix cannot show because scripted commanders do not defeat each other.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: With most city hexes at turn 5 and a run limit of 10, the match plays turns 1 to 5, ends in the phase Ended with the reason turn limit, and every seat has a place (the ended state's own turn number is already the next one).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMatchEndsByItsVictoryRule()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 10, prepare: opening => opening with { Settings = opening.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 5) } });

        MatchState finished = await harness.Running;

        Assert.Equal(MatchPhase.Ended, finished.Phase);
        Assert.Equal(5, harness.Store.States.Where(state => state.Phase == MatchPhase.Planning).Max(state => state.TurnNumber));
        Assert.Equal(MatchPhase.Ended, harness.Store.States[^1].Phase);
        Assert.Equal(GameEndReason.TurnLimit, finished.Result?.Reason);
        Assert.Equal(3, finished.Seats.Length);
        Assert.All(finished.Seats, seat => Assert.NotNull(seat.Place));
    }
}
