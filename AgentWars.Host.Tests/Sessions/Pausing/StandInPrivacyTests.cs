using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Keys;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Pausing;

/// <summary>What the stand-in commander wrote for a person, and where its key may and may not appear.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stances, postures and agreements that a stand-in recorded are left out until the match ends, and that the stand-in's key is in no log line and no message.</para>
/// <para>When to use: Run by the test runner, in the collection that owns the logger.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
[Collection("SharedLogger")]
public sealed class StandInPrivacyTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>The key of the stand-in.</summary>
    private const string StandInKey = "stand-in-key-not-real-leak";

    /// <summary>Puts the logger back.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    private static RelationsHistory History() => new RelationsHistory()
        .Put(new StanceEntry(new SeatId(2), new SeatId(1), 1, Stance.Hostile, 1))
        .Put(new StanceEntry(new SeatId(3), new SeatId(1), 1, Stance.Friendly, 1))
        .Put(new PostureEntry(new SeatId(2), 1, Posture.Blitz, true, true))
        .Put(new PostureEntry(new SeatId(3), 1, Posture.Overland, true, true))
        .Put(new AgreementEntry(1, new SeatId(2), new SeatId(3), AgreementKind.NonAggression, 1))
        .Put(new AgreementEntry(2, new SeatId(3), new SeatId(2), AgreementKind.NonAggression, 1))
        .Put(new AgreementVersion(1, 1, AgreementStatus.Active, 5, new AgreementIntention(AgreementIntent.PlanToBreak, "SECRET-REASON")))
        .Put(new AgreementVersion(2, 1, AgreementStatus.Active, 5, new AgreementIntention(AgreementIntent.Keep, "OPEN-REASON")))
        .Put(new AgreementVerdict(1, 2, AgreementDecision.Break, "SECRET-VERDICT"))
        .Put(new AgreementAttack(1, 2, 3));

    private MatchState Opening(Func<MatchSeat, MatchSeat> change) =>
        new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HAA"), 1, new SeededRandomSources()).State.WithSeat(new SeatId(2), change);

    /// <summary>Everything that the stand-in recorded is left out while the match runs, and what the others recorded stays.</summary>
    [Fact]
    public void WhatTheStandInRecordedIsLeftOutWhileTheMatchRuns()
    {
        MatchState state = Opening(seat => seat with { IsStandIn = true });

        RelationsHistory shown = StandInPrivacy.Visible(state, History());

        Assert.Equal([3], shown.Stances.Select(entry => entry.Seat.Number));
        Assert.Equal([3], shown.Postures.Select(entry => entry.Seat.Number));
        Assert.Equal([2], shown.Agreements.Select(entry => entry.Id));
        Assert.Equal([2], shown.Versions.Select(entry => entry.Id));
        Assert.Empty(shown.Verdicts);
        Assert.Empty(shown.Attacks);
    }

    /// <summary>A player who has come back does not read what the stand-in wrote either, while the match runs.</summary>
    [Fact]
    public void AReturnedPlayerDoesNotReadWhatTheStandInWroteEither()
    {
        MatchState state = Opening(seat => seat with { Kind = SeatKind.Human, IsStandIn = false });

        RelationsHistory shown = StandInPrivacy.Visible(state, History());

        Assert.DoesNotContain(shown.Stances, entry => entry.Seat.Number == 2);
        Assert.DoesNotContain(shown.Versions, entry => entry.Intention.Reason == "SECRET-REASON");
    }

    /// <summary>A player who has come back reads the agreements that their own stand-in made, and only those.</summary>
    [Fact]
    public void AReturnedPlayerReadsTheAgreementsOfTheirOwnStandInAndNothingElse()
    {
        MatchState state = Opening(seat => seat with { Kind = SeatKind.Human, IsStandIn = false });

        RelationsHistory shown = StandInPrivacy.Visible(state, History(), new SeatId(2));

        Assert.Equal([1, 2], shown.Agreements.Select(entry => entry.Id).Order());
        Assert.Contains(shown.Versions, entry => entry.Intention.Reason == "SECRET-REASON");
        Assert.Single(shown.Verdicts);
        Assert.Single(shown.Attacks);
        Assert.DoesNotContain(shown.Stances, entry => entry.Seat.Number == 2);
        Assert.DoesNotContain(shown.Postures, entry => entry.Seat.Number == 2);
    }

    /// <summary>Another player, and the seat that the stand-in still plays, read none of it.</summary>
    [Fact]
    public void AnotherPlayerOrAStandInSeatReadsNoneOfTheStandInsAgreements()
    {
        MatchState returned = Opening(seat => seat with { Kind = SeatKind.Human, IsStandIn = false });
        MatchState playing = Opening(seat => seat with { IsStandIn = true });

        Assert.DoesNotContain(StandInPrivacy.Visible(returned, History(), new SeatId(1)).Agreements, entry => entry.Id == 1);
        Assert.DoesNotContain(StandInPrivacy.Visible(playing, History(), new SeatId(2)).Agreements, entry => entry.Id == 1);
    }

    /// <summary>Everything is shown once the match has ended.</summary>
    [Fact]
    public void EverythingIsShownWhenTheMatchHasEnded()
    {
        MatchState state = Opening(seat => seat with { IsStandIn = true }) with { Phase = MatchPhase.Ended };

        RelationsHistory shown = StandInPrivacy.Visible(state, History());

        Assert.Equal(History().Count, shown.Count);
    }

    /// <summary>A seat that no person holds shows all of what it recorded, as before.</summary>
    [Fact]
    public void AnOrdinaryAiSeatIsNotHidden()
    {
        MatchState state = Opening(seat => seat);

        Assert.Equal(History().Count, StandInPrivacy.Visible(state, History()).Count);
    }

    /// <summary>The stand-in's key is in no log line and in no message that a client reads.</summary>
    [Fact]
    public async Task TheStandInKeyIsInNoLogLineAndNoMessage()
    {
        var sink = new KeyLogSink();
        GameLog.Configure(LogLevel.Trace, sink);
        var calls = new StandInModelCalls();
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        var setup = new StandInSetup(new ApiKey(StandInKey), "stand/in-model", null, ProviderSort.Throughput, DoctrineChoice.Balanced);
        harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup { HostSeat = 1, TurnLimit = 3, LedSeats = new HashSet<int>(), StandIn = setup, WaitsForObserver = false, Prepare = state => state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } } });
        await using (harness)
        {
            TestClient host = await harness.ConnectSeatedClientAsync(1);
            TestClient other = await harness.ConnectSeatedClientAsync(2);
            await host.WaitForViewAsync(update => update.Seats.Length == 2);
            await other.DisposeAsync();
            await ClockTestKit.ReceivedAsync<PauseUpdate>(host, update => update.Paused && update.QuestionOpen);
            await host.SendAsync(new AnswerDropRequest(new SeatId(2), DropAnswer.StandIn));
            await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await harness.WaitUntilAsync(() => calls.Of("stand/in-model").Length > 0);
            await ClockTestKit.ReceivedAsync<CommanderWordsUpdate>(host, update => update.Lines.Any(line => line.Broadcast == StandInModelCalls.BroadcastOf(2)));

            string[] encoded = [.. host.Received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
            Assert.All(encoded, text => Assert.DoesNotContain(StandInKey, text, StringComparison.Ordinal));
        }

        Assert.NotEmpty(sink.Lines);
        Assert.All(sink.Lines, line => Assert.DoesNotContain(StandInKey, line, StringComparison.Ordinal));
    }
}
