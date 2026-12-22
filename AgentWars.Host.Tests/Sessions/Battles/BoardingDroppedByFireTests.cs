using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>A boarding that the beat's own fire makes impossible is dropped, and the beat is played.</summary>
/// <remarks>
/// <para>Purpose: A refusal that the dice decide would tell the player part of the dice before the beat is played. Only a boarding that is wrong from the start, whatever the dice do, refuses a beat.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: A boarding whose passenger or carrier the fire destroys is dropped and the beat is played; a boarding that is wrong from the start is refused with its text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BoardingDroppedByFireTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static readonly SeatId Me = new(1);

    /// <summary>Makes a battle where seat 1 has infantry and aircraft against a crowd of seat 2's aircraft and armor.</summary>
    private MatchState Fighting()
    {
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell hex = BattleScenes.PortHex(maps.Map, opening);
        MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = Every } }, hex, 1, 2);
        state = BattleScenes.With(state, hex, 1, UnitType.Air, UnitType.Infantry, UnitType.Armor);
        state = BattleScenes.With(state, hex, 2, UnitType.Air, UnitType.Air, UnitType.Air, UnitType.Armor, UnitType.Armor, UnitType.Armor);
        return BattleSession.Start(maps.Map, state, hex, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");
    }

    private static BeatEmbark Boarding(ref MatchState state)
    {
        Battle battle = state.Battle!;
        SubUnit[] own = [.. battle.SubUnits.Where(unit => unit.Owner == Owner.Of(Me))];
        SubUnit flying = own.First(unit => unit.Type == UnitType.Air);
        SubUnit passenger = own.First(unit => unit.Type == UnitType.Infantry);
        state = state with { Battle = battle with { SubUnits = [.. battle.SubUnits.Select(unit => unit.Id == passenger.Id ? unit with { Cell = flying.Cell } : unit.Owner == Owner.Of(new SeatId(2)) && unit.Type == UnitType.Armor ? unit with { Cell = flying.Cell } : unit)] } };
        return new BeatEmbark(passenger.Id, flying.Id);
    }

    /// <summary>A boarding of a unit that the beat's fire destroys is dropped, and the beat is played.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new rule on a seed that the test finds by playing the same orders on each seed. The enemy armor stands on the cell of the boarding, so its fire reaches the passenger. The exported beats hold the cases where the carrier or the passenger was destroyed in the reference's own fire.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No refusal, a result with the passenger gone, no boarding kept in the orders, and no link on the roster.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoardingOfAUnitThatTheFireDestroysIsDroppedAndTheBeatIsPlayed()
    {
        MatchState scene = Fighting();
        BeatEmbark boarding = Boarding(ref scene);
        BeatOrders orders = BeatOrders.None with { Embarks = [boarding] };
        SubUnit target = scene.Battle!.SubUnits.First(unit => unit.Id == boarding.Unit);
        SubUnit[] enemy = [.. scene.Battle.SubUnits.Where(unit => unit.Owner == Owner.Of(new SeatId(2)))];
        BeatOrders theirs = BeatOrders.None with
        {
            Ranged = [.. enemy.Where(unit => unit.Type == UnitType.Armor).Select(unit => new BeatFire(unit.Id, target.Cell))],
            Strikes = [.. enemy.Where(unit => unit.Type == UnitType.Air).Select(unit => new BeatStrike(unit.Id, target.Cell, StrikeTarget.Units))],
        };
        for (uint seed = 1; seed <= 2000; seed++)
        {
            MatchState state = scene with { Seed = seed };
            BeatAttempt attempt = BattleBeat.Resolve(maps.Map, state, [(Me, orders), (new SeatId(2), theirs)], new SeededRandomSources());
            Assert.Null(attempt.Failure);
            BeatResult result = attempt.Result ?? throw new InvalidOperationException("No result");
            if (result.Battle.SubUnits.Any(unit => unit.Id == boarding.Unit))
            {
                continue;
            }

            Assert.Empty(attempt.Lead.Embarks);
            Assert.Equal(state.Battle!.Beat + 1, result.Battle.Beat);
            Assert.All(result.State.Units.Where(unit => unit.Owner == Owner.Of(Me)), unit => Assert.Null(unit.Carrier));
            Assert.All(result.Battle.SubUnits, unit => Assert.NotEqual(boarding.Carrier, unit.EmbarkedOn));
            return;
        }

        Assert.Fail("No seed in the range makes the fire destroy the passenger.");
    }

    /// <summary>A boarding on a carrier that the beat's fire destroys is dropped, and the beat is played.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the new rule for a destroyed carrier with no seed search. Every die rolls a 1, so the enemy armor's fire at the cell of the boarding hits, and the aircraft, which has the lowest defense there, is the first casualty.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No refusal, a result without the carrier, no boarding kept in the orders, and no unit of the player aboard anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoardingOnACarrierThatTheFireDestroysIsDroppedAndTheBeatIsPlayed()
    {
        MatchState scene = Fighting();
        BeatEmbark boarding = Boarding(ref scene);
        SubUnit carrier = scene.Battle!.SubUnits.First(unit => unit.Id == boarding.Carrier);
        BeatOrders orders = BeatOrders.None with { Embarks = [boarding] };
        BeatOrders theirs = BeatOrders.None with
        {
            Ranged = [.. scene.Battle.SubUnits.Where(unit => unit.Owner == Owner.Of(new SeatId(2)) && unit.Type == UnitType.Armor).Select(unit => new BeatFire(unit.Id, carrier.Cell))],
        };

        BeatAttempt attempt = BattleBeat.Resolve(maps.Map, scene, [(Me, orders), (new SeatId(2), theirs)], new LowestFaces());

        Assert.Null(attempt.Failure);
        BeatResult result = attempt.Result ?? throw new InvalidOperationException("No result");
        Assert.DoesNotContain(result.Battle.SubUnits, unit => unit.Id == carrier.Id);
        Assert.Empty(attempt.Lead.Embarks);
        Assert.Equal(scene.Battle!.Beat + 1, result.Battle.Beat);
        Assert.All(result.Battle.SubUnits, unit => Assert.NotEqual(carrier.Id, unit.EmbarkedOn));
        Assert.All(result.State.Units.Where(unit => unit.Owner == Owner.Of(Me)), unit => Assert.Null(unit.Carrier));
    }

    /// <summary>Random sources whose every draw is 0, so every die rolls a 1 and hits.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the fire of a beat certain without a seed search.</para>
    /// <para>When to use: By the destroyed-carrier case.</para>
    /// <para>Expected outcome: Every stream answers 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class LowestFaces : IRandomSources
    {
        /// <summary>Opens a stream that always answers 0.</summary>
        /// <param name="stream">The stream.</param>
        public IRandomSource Open(RandomSequence stream) => new Zero();

        private sealed class Zero : IRandomSource
        {
            public double NextDouble() => 0.0;
        }
    }

    /// <summary>A boarding that is wrong from the start is refused with its text before anything is played.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a refusal that no dice decide is kept.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's text, from the beat and from the commit check, and no random stream opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABoardingThatIsWrongFromTheStartIsStillRefusedWithItsText()
    {
        MatchState scene = Fighting();
        SubUnit[] own = [.. scene.Battle!.SubUnits.Where(unit => unit.Owner == Owner.Of(Me))];
        BeatOrders orders = BeatOrders.None with { Embarks = [new BeatEmbark(own.First(unit => unit.Type == UnitType.Armor).Id, own.First(unit => unit.Type == UnitType.Air).Id)] };
        var counting = new CountingSources();
        BeatAttempt attempt = BattleBeat.Resolve(maps.Map, scene, [(Me, orders)], counting);
        Assert.Equal("An air unit can carry only infantry.", attempt.Failure);
        Assert.Null(attempt.Result);
        Assert.Equal(0, counting.Opened);
        Assert.Equal(attempt.Failure, CommitCheck(scene, orders));
    }

    /// <summary>Random sources that count the streams opened.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a refused beat opens no stream, so it leaves the match's draws alone.</para>
    /// <para>When to use: By the refused-boarding case.</para>
    /// <para>Expected outcome: <see cref="Opened"/> is the number of calls to <see cref="Open"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class CountingSources : IRandomSources
    {
        /// <summary>The number of streams opened.</summary>
        public int Opened { get; private set; }

        /// <summary>Counts the call and opens a seeded stream.</summary>
        /// <param name="stream">The stream.</param>
        public IRandomSource Open(RandomSequence stream)
        {
            Opened++;
            return new SeededRandomSources().Open(stream);
        }
    }

    private string? CommitCheck(MatchState state, BeatOrders orders) =>
        new HostedMatch(maps.Map, state, new SeededRandomSources()).Battles.CheckBeat(Me, orders);
}
