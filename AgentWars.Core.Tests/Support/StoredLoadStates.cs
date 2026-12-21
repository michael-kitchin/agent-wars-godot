using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Sample states with the facts that a load needs.</summary>
/// <remarks>
/// <para>Purpose: Gives the coverage test a value for the commanders, tallies, former players, battle notes, destroyed parents, waiting battles and battle messages, apart from the other samples.</para>
/// <para>When to use: By <see cref="StoredStates.All"/>.</para>
/// <para>Expected outcome: Samples whose values differ from the defaults.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StoredLoadStates
{
    /// <summary>Gets the samples.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the states for <see cref="StoredStates.All"/>.</para>
    /// <para>When to use: By the coverage and round-trip tests.</para>
    /// <para>Expected outcome: Two named samples with their maps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<(string Name, GameMap Map, MatchState State)> All() =>
    [
        ("commanders and tallies on six seats", StoredStates.Map("global"), SixCommanders()),
        ("an open battle with notes, losses and waiting battles", StoredStates.Map("caribbean"), BattleFacts()),
    ];

    /// <summary>Six seats with model settings, tallies and a former player.</summary>
    /// <remarks>
    /// <para>Purpose: Varies the model, effort, sort, cost, count and former nickname.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Three AI seats with settings, one of them a former player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState SixCommanders() => StoredStates.SixSeats()
        .WithSeat(new SeatId(2), seat => seat with { Commander = new SeatCommander("anthropic/claude-test", null, ProviderSort.Throughput), Tally = new CommanderTally(0.5, 1, TimeSpan.FromMilliseconds(2000)) })
        .WithSeat(new SeatId(4), seat => seat with { Commander = new SeatCommander(null, "low", ProviderSort.Nitro), FormerPlayer = new FormerPlayer(null) })
        .WithSeat(new SeatId(6), seat => seat with { Commander = new SeatCommander("vendor/other-model", "high", ProviderSort.Latency), Tally = new CommanderTally(12.345678, 40, TimeSpan.FromMilliseconds(98765)) });

    /// <summary>An open battle with every fact that a load keeps of it.</summary>
    /// <remarks>
    /// <para>Purpose: Varies the beat notes, the beat entries, the loss entries, the destroyed parents, the waiting battles, the battle messages and a code that is not the kind's.</para>
    /// <para>When to use: By the samples and by the storage tests.</para>
    /// <para>Expected outcome: A state with an open battle between seat 2 and Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState BattleFacts()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredBattleStates.TwoPartyBattle();
        Battle battle = state.Battle!;
        BattleId open = battle.Id;
        var older = new BattleId("tb-8140fffffffffff-3-1");
        MatchUnit[] units = [.. state.Units.Where(unit => unit.Owner.Seat == new SeatId(1)).Take(2)];
        HexCell[] land = [.. map.Hexes.Values.Where(candidate => candidate.Terrain == TerrainKind.Plains).Select(candidate => candidate.Cell).Take(2)];
        LostUnit infantry = new(UnitType.Infantry, "I Infantry", units[0].Id);
        LostUnit armor = new(UnitType.Armor, "II Armored", null, new LossAttribution(Owner.Of(new SeatId(1)), land[0], [Owner.Neutral], [new LossKiller(units[1].Id, UnitType.Armor)]));
        LostUnit plane = new(UnitType.Air, "I Air Wing", units[1].Id, new LossAttribution(Owner.Neutral, null, null, []));
        LostUnit ship = new(UnitType.Naval, "I Fleet", null, new LossAttribution(Owner.Of(new SeatId(2)), land[1], [Owner.Of(new SeatId(1)), Owner.Neutral], [new LossKiller(units[0].Id, UnitType.Infantry), new LossKiller(units[1].Id, UnitType.Missile)]));
        PlayerLossSummary some = PlayerLossSummary.Empty with { Ranged = [infantry], Other = [armor] };
        PlayerLossSummary every = new([infantry], [armor, plane], [ship], [plane], [ship, armor], [infantry]);
        BattleBeatNote[] notes =
        [
            new(1, "Hold the pass.", some, PlayerLossSummary.Empty),
            new(2, null, every, some),
            new(4, "A note with no entry.", PlayerLossSummary.Empty, PlayerLossSummary.Empty),
            new(5, "Right.", PlayerLossSummary.Empty, PlayerLossSummary.Empty),
        ];
        BattleBeatEntry[] entries =
        [
            new(open, 1, "Hold the pass.", "We hold.") { StrategicTurn = 6 },
            new(open, 3, "Dig in.", "Entry only.") { StrategicTurn = 6 },
            new(open, 5, "Left.", "Strategy differs.") { StrategicTurn = 6 },
            new(older, 2, null, "An older battle.") { StrategicTurn = 3 },
        ];
        BattleLossEntry[] losses = [new(open, 6, "{\"own\":1}", null), new(older, 3, null, "{\"other\":2}")];
        MatchState seated = state
            .WithSeat(new SeatId(2), seat => seat with
            {
                Code = new SideCode(SeatKind.Human, 2),
                Commander = new SeatCommander("openai/gpt-test", "medium", ProviderSort.Price),
                Tally = new CommanderTally(1.2345, 7, TimeSpan.FromMilliseconds(4321)),
                BattleNotes = [.. notes],
                FormerPlayer = new FormerPlayer("Lovelace"),
                Memory = seat.Memory with { BattleBeats = [.. entries], BattleLosses = [.. losses], TurnNotes = [new TurnNote(6, "A strategic note.")], Broadcasts = [new Broadcast(6, "A broadcast.")] },
            });
        return seated with
        {
            ChosenBattles = [.. land],
            TurnPlans = new TurnPlans(seated.TurnNumber, [new SeatTurnPlan(new SeatId(1), false, false, new AgentWars.Core.Orders.OrderSet
            {
                Boardings = [new AgentWars.Core.Orders.BoardingOrder(units[0].Id, units[1].Id)],
                Moves = [new AgentWars.Core.Movement.UnitMove(units[0].Id, land[0]), new AgentWars.Core.Movement.UnitMove(units[1].Id, land[1])],
                RangedAttacks = [new AgentWars.Core.Orders.RangedAttack(units[0].Id, land[1])],
                AirStrikes = [new AgentWars.Core.Orders.AirStrike(units[1].Id, land[0], AgentWars.Core.Orders.StrikeTarget.Urban)],
                Ferries = [new AgentWars.Core.Orders.FerryOrder(units[1].Id, land[1])],
                AirDrops = [new AgentWars.Core.Orders.AirDropOrder(units[1].Id, land[0])],
                MissileLaunches = [new AgentWars.Core.Orders.MissileLaunch(units[0].Id, land[1])],
            })]),
            ConsultBasis = new ConsultBasis(
                seated.TurnNumber,
                [new SeatConsultFacts(new SeatId(1), [units[0].Id, units[1].Id], [units[1].Id], true, true)],
                [units[1].Id],
                [],
                new BattleSkips(open.Value, 1, [new SeatId(1), new SeatId(2)])),
            Battle = battle with
            {
                DestroyedParents =
                [
                    new DestroyedBattleParent(units[0] with { IsMercenary = true, FormedTurn = 4 }, "I Infantry"),
                    new DestroyedBattleParent(units[1] with { Carrier = units[0].Id }, "II Armored"),
                ],
            },
            Diplomacy = seated.Diplomacy with
            {
                Messages =
                [
                    .. seated.Diplomacy.Messages,
                    new SideMessage(40, new SeatId(2), new SeatId(1), "In the battle.", 6, false) { Battle = open, Beat = 3 },
                    new SideMessage(41, new SeatId(1), null, "On the strategic map.", 6, true),
                ],
            },
        };
    }
}
