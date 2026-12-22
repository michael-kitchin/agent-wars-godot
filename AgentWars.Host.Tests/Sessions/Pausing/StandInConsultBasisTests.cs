using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Consultations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Core.Randomness;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>What decides whether a seat is asked, when the seat goes from the stand-in back to its player.</summary>
/// <remarks>
/// <para>Purpose: Proves that the facts of the last turn and the verdict of the open beat, which were taken for the stand-in, are dropped when the player gets the seat back, both live and in the match file. A seat that a person plays never has an entry, so the hand-over to the stand-in has nothing to drop, and a stand-in's first turn is always asked.</para>
/// <para>When to use: Run it after a change to the stand-in, the consultation policy or the keeper.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class StandInConsultBasisTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The model of the stand-in.</summary>
    private const string StandInModel = "stand/in-model";

    /// <summary>The seat that the stand-in plays.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>Makes the setup of the stand-in.</summary>
    private static StandInSetup Setup() => new(new ApiKey("stand-in-key-not-real"), StandInModel, null, ProviderSort.Throughput, DoctrineChoice.Balanced);

    /// <summary>Makes the session ask the host what to do when a player drops.</summary>
    private static MatchState AskHost(MatchState state) =>
        state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } };

    /// <summary>Starts a match of two humans with the stand-in set up.</summary>
    private ModelSessionHarness Start(StandInModelCalls calls)
    {
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup
        {
            HostSeat = 1,
            TurnLimit = 6,
            LedSeats = new HashSet<int>(),
            StandIn = Setup(),
            WaitsForObserver = false,
            Prepare = AskHost,

        });
        return harness;
    }

    /// <summary>Tells whether the stored basis holds an entry of the stand-in's seat for the last turn.</summary>
    private static bool HasEntry(ConsultBasis? basis) => basis is not null && basis.Seats.Any(entry => entry.Seat == Two);


    /// <summary>Waits until the newest stored state has the seat back in its player's hands.</summary>
    private static Task ReturnedAsync(ModelSessionHarness harness) =>
        harness.WaitUntilAsync(() => harness.Store.States[^1].Seats[1] is { Kind: SeatKind.Human, IsStandIn: false } && harness.Match.State.Seats[1] is { IsStandIn: false });

    private static SeatStatus StatusOf(SeatViewUpdate update, int seat) => update.Seats.First(row => row.Seat.Number == seat);

    /// <summary>The player who comes back is not judged on the turn that the stand-in played.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in plays a whole turn, so the facts of that turn have an entry for its seat. When the player gets the seat back, that entry must go, from the match and from the file, or a later leader of the seat could be skipped on it.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The file had the entry while the stand-in played, and neither the match nor the file has it after the return.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task TheFactsOfTheStandInsTurnAreDroppedWhenThePlayerReturns()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await host.WaitForViewAsync(update => update.Seats.Length == 2);
        await other.DisposeAsync();
        await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
        await host.SendAsync(new AnswerDropRequest(Two, DropAnswer.StandIn));
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2 && StatusOf(update, 2) is { IsStandIn: true, Phase: SeatPhase.Ready });
        await host.SendAsync(new ReadyRequest(2, OrderSet.Empty));
        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.TurnNumber == 3 && HasEntry(state.ConsultBasis)));

        await harness.ConnectSeatedClientAsync(2);
        await ReturnedAsync(harness);

        Assert.False(HasEntry(harness.Store.States[^1].ConsultBasis));
        Assert.False(harness.Match.LastFacts?.Marched.ContainsKey(Two) ?? false);
    }

    /// <summary>A leader change takes the seat out of the open beat's verdict and out of the last turn's facts, and leaves the other seats alone.</summary>
    /// <remarks>
    /// <para>Purpose: The verdict after a beat leaves a led seat alone for its leader then. The stand-in and the player who returns both call the same step, so it is proved here on a battle's open beat, where a quiet beat is hard to bring about in a whole session.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: Before the change both seats are skipped and have facts. After it only the first seat is, in what the keeper would write.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ALeaderChangeTakesTheSeatOutOfTheBeatsVerdictAndTheFacts()
    {
        var one = new SeatId(1);
        MatchState contested = BattleScenes.Contested(maps.Map, new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("AA"), 1, new SeededRandomSources()).State, new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Every), 1, 2);
        MatchState fighting = BattleSession.Start(maps.Map, contested, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
        var match = new HostedMatch(maps.Map, fighting, new SeededRandomSources())
        {
            LastFacts = TurnFacts.Empty with { Marched = TurnFacts.Empty.Marched.Add(one, true).Add(Two, true), Observed = TurnFacts.Empty.Observed.Add(one, false).Add(Two, true) },
        };
        var battling = new BattleConsultations(match, new CommanderRoster(null, null, null, ConsultMode.Events, true), _ => Task.CompletedTask, TimeSpan.FromMinutes(1), TimeProvider.System);
        Battle battle = fighting.Battle!;
        battling.RestoreSkips(new BattleSkips(battle.Id.Value, battle.Beat, [one, Two]));
        BattleSkips before = battling.Skips()!;

        LeaderChange.Forget(match, battling, Two);

        Assert.Equal([one, Two], before.Skipped);
        Assert.Equal([one], battling.Skips()!.Skipped);
        Assert.Equal([one], ConsultBasis.Of(fighting.TurnNumber, match.LastFacts, battling.Skips()).Seats.Select(entry => entry.Seat));
    }
}