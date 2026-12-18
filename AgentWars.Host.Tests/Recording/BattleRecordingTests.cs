using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Recording;

/// <summary>Plays battles in a session and reads what the recorder kept.</summary>
/// <remarks>
/// <para>Purpose: Proves that each beat, each end of a battle and the frame after the battle are recorded once, and that a battle loaded from the last stored state goes on with the next beat.</para>
/// <para>When to use: Run it after a change to the recorder, the keeper or the beat loop.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class BattleRecordingTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Makes a state with an open battle, against Neutral or between two sides.</summary>
    private MatchState Fighting(MatchState opening, bool against)
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        MatchState contested = against
            ? BattleScenes.With(BattleScenes.ContestedOn(opening, hex, 1), hex, 0, UnitType.Infantry) with { Settings = opening.Settings with { Battles = Every } }
            : BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
        return BattleSession.Start(maps.Map, contested, hex, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    /// <summary>Lists the step and type of every recorded event.</summary>
    private static IEnumerable<(StepKey Key, string Type)> Events(RecordingMatchStore store) =>
        store.Steps.SelectMany(step => step.Records.Select(record => (record.Step, record.Type)));

    /// <summary>A battle left by a party has one end without a reason, and one frame after it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the beat events, the end of an exit and the frame of the turn that follows the battle.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: One <c>tactical_resolution</c>, one <c>battle_ended</c> with no reason, and the frame of the turn once, last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnExitIsOneEndWithNoReasonAndOneFrameAfterIt()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 2, prepare: opening => Fighting(opening, false));
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        BattleUpdate first = await host.WaitForAsync<BattleUpdate>(update => update.View is not null);

        await host.SendAsync(new BeatReadyRequest(first.View!.Beat, BeatOrders.None));
        await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == first.View.Beat + 1);
        await host.SendAsync(new ExitBattleRequest());

        // The state loses the battle before the step is written, so the test waits for the step.
        await harness.WaitUntilAsync(() => harness.Store.Steps is [.., { WithFrame: true } newest] && StepKey.Of(newest.State).Battle is null);

        var events = Events(harness.Store).ToArray();
        Assert.Single(events, row => row.Type == RecordTypes.TacticalResolution);
        Assert.Single(events, row => row.Type == RecordTypes.BattleEnded);
        BattleEndedFacts ended = (BattleEndedFacts)harness.Store.Steps.SelectMany(step => step.Records).Single(record => record.Type == RecordTypes.BattleEnded).Payload;
        Assert.Null(ended.Reason);
        MatchStep last = harness.Store.Steps[^1];
        Assert.True(last.WithFrame);
        Assert.Null(StepKey.Of(last.State).Battle);
        Assert.Single(harness.Store.Steps, step => step.WithFrame && StepKey.Of(step.State) == StepKey.Of(last.State));
    }

    /// <summary>A battle that a beat ends has exactly one end, with its reason.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a beat's end is not written a second time when the battle is seen to be gone.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: One <c>battle_ended</c> with the reason and winner of the notice, and a <c>tactical_resolution</c> for each beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABeatThatEndsTheBattleRecordsOneEndWithItsReason()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 2, waitsForObserver: true, prepare: opening => Fighting(opening, false));
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        BattleNotice? told = null;

        // The host records the end before it sends the notice, so the records are complete once the notice is here.
        while (told is null)
        {
            BattleUpdate update = await observer.WaitForAsync<BattleUpdate>(candidate => candidate.View is not null || candidate.Notice?.Ended == true);
            if (update.View is { } view)
            {
                await observer.SendAsync(new BeatReadyRequest(view.Beat, BeatOrders.None));
            }
            else
            {
                told = update.Notice;
            }
        }

        MatchRecord[] records = [.. harness.Store.Steps.SelectMany(step => step.Records)];
        MatchRecord ended = Assert.Single(records, record => record.Type == RecordTypes.BattleEnded);
        var facts = (BattleEndedFacts)ended.Payload;
        Assert.NotNull(facts.Reason);
        Assert.Equal(told.EndReason, facts.Reason);
        Assert.Equal(told.Winner, facts.Winner);
        Assert.Contains(records, record => record.Type == RecordTypes.TacticalResolution);
        Assert.Equal(records.Count(record => record.Type == RecordTypes.TacticalResolution), records.Select(record => record.Step).Where(key => key.Battle is not null).Distinct().Count());
    }

    /// <summary>A battle loaded from the last stored state goes on with the next beat and resolves no beat twice.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the step keys of beats before and after a load do not overlap.</para>
    /// <para>When to use: Run it after a change to the recorder or the load.</para>
    /// <para>Expected outcome: The beat keys of the second session start after the first session's last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALoadedBattleGoesOnWithTheNextBeat()
    {
        MatchState stored;
        int[] before;
        await using (var first = new SessionTestHarness(maps.Map, "HA", turnLimit: 2, prepare: opening => Fighting(opening, false)))
        {
            TestClient host = await first.ConnectSeatedClientAsync(1);
            BattleUpdate view = await host.WaitForAsync<BattleUpdate>(update => update.View is not null);
            await host.SendAsync(new BeatReadyRequest(view.View!.Beat, BeatOrders.None));
            await host.WaitForAsync<BattleUpdate>(update => update.View?.Beat == view.View.Beat + 1);
            await first.WaitUntilAsync(() => first.Store.Steps.Any(step => step.Records.Any(record => record.Type == RecordTypes.TacticalResolution)));
            stored = first.Store.Steps[^1].State;
            before = [.. first.Store.Steps.SelectMany(step => step.Records).Where(record => record.Type == RecordTypes.TacticalResolution).Select(record => record.Step.Beat)];
        }

        Assert.NotNull(stored.Battle);
        await using var second = new SessionTestHarness(maps.Map, "HA", turnLimit: 2, isLoaded: true, prepare: _ => stored);
        TestClient again = await second.ConnectSeatedClientAsync(1);
        BattleUpdate resumed = await again.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await again.SendAsync(new BeatReadyRequest(resumed.View!.Beat, BeatOrders.None));
        await again.WaitForAsync<BattleUpdate>(update => update.View?.Beat == resumed.View.Beat + 1);
        await second.WaitUntilAsync(() => second.Store.Steps.Any(step => step.Records.Any(record => record.Type == RecordTypes.TacticalResolution)));

        int[] after = [.. second.Store.Steps.SelectMany(step => step.Records).Where(record => record.Type == RecordTypes.TacticalResolution).Select(record => record.Step.Beat)];
        Assert.Equal(before.Max() + 1, after.Min());
        Assert.Equal(stored.Battle!.Beat, resumed.View.Beat);
    }

    /// <summary>A held turn with two chosen battles records the turn, then each battle in turn, then one frame.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the events of the turn come first, that each battle is closed before the next one starts, and that the frame of the next turn comes once and last.</para>
    /// <para>When to use: Run it after a change to the recorder or to the turn's battle loop.</para>
    /// <para>Expected outcome: The turn's events, then two starts and two ends alternating, and the frame of turn 2 as the last step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHeldTurnWithTwoChosenBattlesRecordsTheTurnThenEachBattleInOrder()
    {
        var againstAi = new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);
        HexCell near = BattleScenes.Hex(maps.Map);
        HexCell far = default;
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, prepare: opening =>
        {
            MatchState first = BattleScenes.Contested(maps.Map, opening, againstAi, 1, 2);
            // A battle that is offered when the turn resolves needs a hex where the battle can be placed, and not every hex has room.
            HexCell[] candidates = [.. maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Plains && hex.Cell != near).Select(hex => hex.Cell).Order()];
            far = candidates.First(cell => BattleStart.Place(maps.Map, BattleScenes.ContestedOn(first, cell, 3, 2), cell, new BattleId("probe"), new SeededRandomSources(), true).Battle is not null);
            return BattleScenes.ContestedOn(first, far, 3, 2);
        });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        // Each asked human chooses one hex. The chosen battles are fought one after the other once every human has answered.
        await first.WaitForAsync<BattleOfferUpdate>(_ => true);
        await first.SendAsync(new BattleChoiceRequest(1, near));
        await third.WaitForAsync<BattleOfferUpdate>(_ => true);
        await third.SendAsync(new BattleChoiceRequest(1, far));
        foreach ((TestClient fighter, HexCell hex) in new[] { (first, near), (third, far) })
        {
            await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == hex);
            await fighter.WaitForAsync<BattleUpdate>(update => update.View is not null);
            await fighter.SendAsync(new ExitBattleRequest());
            await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex != hex);
        }

        // The state moves on before the step is written, so the test waits for the step.
        await harness.WaitUntilAsync(() => harness.Store.Steps is [.., { WithFrame: true } newest] && newest.State.TurnNumber == 2 && StepKey.Of(newest.State).Battle is null);
        string[] types = [.. harness.Store.Steps.SelectMany(step => step.Records).Select(record => record.Type)];
        int resolution = Array.IndexOf(types, RecordTypes.StrategicResolution);
        int[] starts = [.. types.Select((type, index) => (type, index)).Where(row => row.type == RecordTypes.BattleStarted).Select(row => row.index)];
        int[] ends = [.. types.Select((type, index) => (type, index)).Where(row => row.type == RecordTypes.BattleEnded).Select(row => row.index)];

        Assert.True(resolution >= 0 && resolution < starts[0], "The turn's events come before the first battle.");
        Assert.Equal(2, starts.Length);
        Assert.Equal(2, ends.Length);
        Assert.True(starts[0] < ends[0] && ends[0] < starts[1] && starts[1] < ends[1], "Each battle is closed before the next one starts.");
        HexCell[] hexes = [.. harness.Store.Steps.SelectMany(step => step.Records).Where(record => record.Type == RecordTypes.BattleStarted).Select(record => ((BattleStartedFacts)record.Payload).Hex)];
        Assert.Equal([near, far], hexes);
        MatchStep last = harness.Store.Steps[^1];
        Assert.True(last.WithFrame);
        Assert.Equal(2, last.State.TurnNumber);
        Assert.Null(StepKey.Of(last.State).Battle);
        Assert.Single(harness.Store.Steps, step => step.WithFrame && StepKey.Of(step.State) == StepKey.Of(last.State));
    }
}
