using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Talk;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Units;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests when a model is asked inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Proves a model is not asked while planning is off or in a battle against Neutral, and that starting planning takes back the plan of a led party that was not asked.</para>
/// <para>When to use: Run it after a change to the battle's consultations.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattlePlanningTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>The seat that the model leads.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>Makes the battle consultations of a match whose second seat a model leads.</summary>
    private static BattleConsultations Consultations(HostedMatch match, bool planning, out CommanderRoster roster)
    {
        roster = Led(Two, planning);
        match.SetLedSeats(roster.LedSeats);
        return new BattleConsultations(match, roster, _ => Task.CompletedTask, TimeSpan.FromSeconds(30), TimeProvider.System);
    }

    /// <summary>Makes a roster with one model-led seat, with planning on or off.</summary>
    private static CommanderRoster Led(SeatId seat, bool planning)
    {
        var setup = new CommanderSetup(new ApiKey("test-key-one"), "test/alpha", null, ProviderSort.Throughput);
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text("{}")));
        var led = new Dictionary<SeatId, ModelSeat> { [seat] = SeatLeads.Lead(calls, setup, ConsultMode.Events) };
        return new CommanderRoster(led, new Dictionary<SeatId, CommanderSetup> { [seat] = setup }, calls, ConsultMode.Events, planning);
    }

    /// <summary>Makes a match with an open battle, against Neutral or between two sides.</summary>
    private HostedMatch Fighting(bool neutral)
    {
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, random).State;
        var hex = BattleScenes.Hex(maps.Map);
        MatchState contested = neutral
            ? BattleScenes.With(BattleScenes.ContestedOn(opening, hex, 1), hex, 0, UnitType.Infantry) with { Settings = opening.Settings with { Battles = Every } }
            : BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
        return new HostedMatch(maps.Map, BattleSession.Start(maps.Map, contested, hex, random).State!, random);
    }

    /// <summary>A model is asked for a battle against an AI side only while planning is on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the planning switch reaches the battle.</para>
    /// <para>When to use: Run it after a change to <c>Wants</c>.</para>
    /// <para>Expected outcome: Wants is true with planning on and false with it off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelIsAskedOnlyWhilePlanningIsOn()
    {
        HostedMatch on = Fighting(false);
        HostedMatch off = Fighting(false);

        Assert.True(Consultations(on, true, out _).Wants(Two));
        Assert.False(Consultations(off, false, out _).Wants(Two));
    }

    /// <summary>A model is not asked in a battle whose other party is Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the Neutral rule.</para>
    /// <para>When to use: Run it after a change to <c>Wants</c>.</para>
    /// <para>Expected outcome: Wants is false for the seat in a battle against Neutral, though planning is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelIsNotAskedInABattleAgainstNeutral()
    {
        HostedMatch match = Fighting(true);
        match.Adopt(AgentWars.Core.Seats.SeatHandover.ToAi(match.State, new SeatId(1)));
        CommanderRoster roster = Led(new SeatId(1), true);
        match.SetLedSeats(roster.LedSeats);
        var battling = new BattleConsultations(match, roster, _ => Task.CompletedTask, TimeSpan.FromSeconds(30), TimeProvider.System);

        Assert.True(battling.Leads(new SeatId(1)));
        Assert.False(battling.Wants(new SeatId(1)));
    }

    /// <summary>Starting planning takes back the plan of a led party that was not asked.</summary>
    /// <remarks>
    /// <para>Purpose: A party that committed empty orders while planning was off is asked now, and a party that was asked keeps its plan.</para>
    /// <para>When to use: Run it after a change to <c>ResumePlanning</c>.</para>
    /// <para>Expected outcome: The plan of the led seat is gone after the call, and the scripted seat's plan stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartingPlanningTakesBackThePlanOfAPartyThatWasNotAsked()
    {
        HostedMatch match = Fighting(false);
        BattleConsultations battling = Consultations(match, false, out _);
        match.Battles.CommitBeat(Two, BeatOrders.None);
        match.Battles.CommitBeat(new SeatId(1), BeatOrders.None);

        battling.ResumePlanning();

        Assert.False(match.Battles.HasPlan(Two));
        Assert.True(match.Battles.HasPlan(new SeatId(1)));
    }

    /// <summary>The settled talks of a seat whose player came back leave the seat out of the beat's consultations.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in's talks can settle after its player came back and its commander was released. The loop must not read a commander that is gone, because that fault ends the session and so the match.</para>
    /// <para>When to use: Run it after a change to the settled talks or to the release of a stand-in.</para>
    /// <para>Expected outcome: The talks are stored, no consultation is started for the seat, and nothing throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TalksThatSettleAfterTheSeatLostItsCommanderStartNoConsultation()
    {
        HostedMatch match = Fighting(false);
        CommanderRoster roster = Led(Two, true);
        match.SetLedSeats(roster.LedSeats);
        var posted = new List<SessionEvent>();
        var battling = new BattleConsultations(match, roster, sessionEvent => { lock (posted) { posted.Add(sessionEvent); } return Task.CompletedTask; }, TimeSpan.FromSeconds(30), TimeProvider.System);
        Battle battle = match.State.Battle!;
        roster.Release(Two);

        bool stored = battling.Talked(new BattleTalkSettled(battle.Id, battle.Beat, [Two], ImmutableSortedDictionary<int, TalkResult>.Empty));

        Assert.True(stored);
        lock (posted)
        {
            Assert.Empty(posted);
        }
    }
}
