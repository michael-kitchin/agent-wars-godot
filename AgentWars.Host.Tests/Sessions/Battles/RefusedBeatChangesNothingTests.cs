using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>A beat that the host refuses changes nothing in the match, the battle or the random draws.</summary>
/// <remarks>
/// <para>Purpose: The reference kept what a beat's fire did to the match when it refused a boarding after the fire. The port refuses a beat only for a reason that no dice decide, before any of it is played, in the commit check and in the beat itself, and the match's own random sources are not opened for a refused beat.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Repeating a refused commit, and resolving a refused beat, leave the state, the battle and the draws as they were.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class RefusedBeatChangesNothingTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static readonly SeatId Me = new(1);

    /// <summary>Counts every source that the match opens.</summary>
    /// <remarks>
    /// <para>Purpose: Shows whether a beat touched the host's random sources.</para>
    /// <para>When to use: Pass it to the hosted match.</para>
    /// <para>Expected outcome: <see cref="Opened"/> counts the opened streams.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class CountingRandomSources : IRandomSources
    {
        private readonly SeededRandomSources _inner = new();

        /// <summary>The number of streams opened so far.</summary>
        public int Opened { get; private set; }

        /// <summary>Opens a stream and counts it.</summary>
        /// <remarks>
        /// <para>Purpose: Passes the call on.</para>
        /// <para>When to use: By the match.</para>
        /// <para>Expected outcome: The inner source.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="stream">The stream.</param>
        public IRandomSource Open(RandomSequence stream)
        {
            Opened++;
            return _inner.Open(stream);
        }
    }

    /// <summary>Makes a match with an open battle where seat 1 has infantry, aircraft and armor on a port hex against seat 2.</summary>
    private (HostedMatch Match, CountingRandomSources Random) Fighting()
    {
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell port = BattleScenes.PortHex(maps.Map, opening);
        MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = Every } }, port, 1, 2);
        state = BattleScenes.With(state, port, 1, UnitType.Air, UnitType.Armor, UnitType.Infantry);
        state = BattleScenes.With(state, port, 2, UnitType.Armor, UnitType.Infantry);
        state = BattleSession.Start(maps.Map, state, port, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
        var random = new CountingRandomSources();
        return (new HostedMatch(maps.Map, state, random), random);
    }

    /// <summary>Finds orders whose fire changes the match and whose boarding is wrong from the start, which refuses the beat before any of it is played.</summary>
    private BeatOrders Refused(MatchState state)
    {
        Battle battle = state.Battle ?? throw new InvalidOperationException("No battle.");
        SubUnit[] own = [.. battle.SubUnits.Where(unit => unit.Owner == Owner.Of(Me))];
        SubUnit flying = own.First(unit => unit.Type == UnitType.Air);
        BeatEmbark[] boardings = [.. own.Where(unit => unit.Type == UnitType.Armor).Select(unit => new BeatEmbark(unit.Id, flying.Id))];
        StrikeTarget[] kinds = [StrikeTarget.Units, StrikeTarget.Urban, StrikeTarget.Airport, StrikeTarget.Seaport];
        foreach (BeatEmbark boarding in boardings)
        {
            foreach (HexCell cell in battle.SubUnits.Select(unit => unit.Cell).Distinct())
            {
                foreach (StrikeTarget kind in kinds)
                {
                    BeatStrike strike = new(flying.Id, cell, kind);
                    BeatAttempt fireOnly = BattleBeat.Resolve(maps.Map, state, [(Me, BeatOrders.None with { Strikes = [strike] })], new SeededRandomSources());
                    BeatOrders both = BeatOrders.None with { Strikes = [strike], Embarks = [boarding] };
                    bool fireChanges = fireOnly.Result is { } result && !result.State.Units.SequenceEqual(state.Units);
                    if (fireChanges && BattleBeat.Resolve(maps.Map, state, [(Me, both)], new SeededRandomSources()).Failure is not null)
                    {
                        return both;
                    }
                }
            }
        }

        throw new InvalidOperationException("The scene has no strike that changes the match.");
    }

    /// <summary>A refused commit check, repeated, changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the commit check keeps neither the fire nor any draw.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The match state is the same object, the battle is unchanged, no stream was opened, and the same text refuses it twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedRefusedCommitCheckChangesNothing()
    {
        (HostedMatch match, CountingRandomSources random) = Fighting();
        MatchState before = match.State;
        BeatOrders orders = Refused(before);

        string? first = match.Battles.CheckBeat(Me, orders);
        string? second = match.Battles.CheckBeat(Me, orders);

        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.Same(before, match.State);
        Assert.Same(before.Battle, match.State.Battle);
        Assert.Equal(0, random.Opened);
    }

    /// <summary>A refused beat, repeated, changes nothing and opens no random source of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the beat itself keeps nothing and draws nothing when it refuses.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The refusal text repeats, the state is the same object, the battle is unchanged, and no stream was opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedRefusedBeatChangesNothingAndDrawsNothing()
    {
        (HostedMatch match, CountingRandomSources random) = Fighting();
        MatchState before = match.State;
        BeatOrders orders = Refused(before);

        match.Battles.CommitBeat(Me, orders);
        BattleRunner runner = match.Battles;
        BeatStep first = runner.ResolveBeat();
        runner.CommitBeat(Me, orders);
        BeatStep second = runner.ResolveBeat();

        Assert.NotNull(first.Refusal);
        Assert.Equal(first.Refusal, second.Refusal);
        Assert.Same(before, match.State);
        Assert.Same(before.Battle, match.State.Battle);
        Assert.Equal(0, random.Opened);
        Assert.False(runner.HasPlan(Me));
    }
}
