using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Applies the production rows of a reply: queues, hires and dismissals.</summary>
/// <remarks>
/// <para>Purpose: Ports the behavior of the reference's production rows, and the two refusals only a commander gets when it dismisses a mercenary.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyProductionApplicationTests
{
    private static readonly SeatId One = new(1);

    private static ReplyRowEffects Apply(ConsultWorkspace workspace, string rows)
    {
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, false, true);
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{rows}]}}", context)!;
        return ReplyApplication.ApplyRows(workspace, reply, context);
    }

    private static (ConsultWorkspace Workspace, MatchUnit Mercenary) MercenaryStart()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell hex = opening.Seats[0].Home.Hexes.First(cell => opening.Infrastructure.GetValueOrDefault(cell).UrbanCells > 0);
        MatchState state = opening with
        {
            Infrastructure = opening.Control.Where(pair => pair.Value == Owner.Of(One) && pair.Key != hex).Aggregate(opening.Infrastructure, (infrastructure, pair) => infrastructure.SetItem(pair.Key, default)),
        };
        HexCell far = MercenaryFixture.OpenHex(map, state);
        state = state with { Control = state.Control.SetItem(far, Owner.Of(One)), Infrastructure = state.Infrastructure.SetItem(far, new HexInfrastructure(3, 0, 0)) };
        MatchUnit mercenary = MercenaryFixture.Unit(state, Owner.Of(One), state.Seats[0].Code, UnitType.Infantry, hex, 80, true);
        state = state with { Units = state.Units.Add(mercenary) };
        return (new ConsultWorkspace(map, state, One), mercenary);
    }

    private static string Dismiss(MatchUnit unit) => $"{{\"action\":\"dismiss_mercenary\",\"unitId\":{ReplyFixture.Q(unit.Id.ToString())}}}";

    [Fact]
    public void ADismissedMercenaryBecomesNeutralAndCounts()
    {
        (ConsultWorkspace workspace, MatchUnit mercenary) = MercenaryStart();

        ReplyRowEffects effects = Apply(workspace, Dismiss(mercenary));

        Assert.Equal(1, effects.ProductionAppliedCount);
        Assert.Empty(effects.DropReasons);
        Assert.Equal(Owner.Neutral, workspace.State.Units.First(unit => unit.Id == mercenary.Id).Owner);
    }

    [Fact]
    public void AMercenaryShipWithUnitsAboardCannotBeFiredByACommander()
    {
        (ConsultWorkspace probe, MatchUnit mercenary) = MercenaryStart();
        MatchUnit ship = mercenary with { Id = new UnitId(mercenary.Id.Side, UnitType.Naval, 81), DisplayOrder = 81 };
        MatchUnit passenger = MercenaryFixture.Unit(probe.State, Owner.Of(One), mercenary.Id.Side, UnitType.Infantry, mercenary.Cell, 82) with { Carrier = ship.Id };
        var workspace = new ConsultWorkspace(probe.Map, probe.State with { Units = probe.State.Units.Add(ship).Add(passenger) }, One);

        ReplyRowEffects effects = Apply(workspace, Dismiss(ship));

        Assert.Equal(0, effects.ProductionAppliedCount);
        Assert.Equal($"production dismiss_mercenary @ {ship.Id}: A ship with units aboard cannot be fired. Unload it first.", Assert.Single(effects.DropReasons));
        Assert.Equal(Owner.Of(One), workspace.State.Units.First(unit => unit.Id == ship.Id).Owner);
    }

    [Fact]
    public void AMercenaryAboardAShipCannotBeFired()
    {
        (ConsultWorkspace probe, MatchUnit mercenary) = MercenaryStart();
        MatchUnit ship = MercenaryFixture.Unit(probe.State, Owner.Of(One), mercenary.Id.Side, UnitType.Naval, mercenary.Cell, 81);
        var workspace = new ConsultWorkspace(probe.Map, probe.State with { Units = [.. probe.State.Units.Select(unit => unit.Id == mercenary.Id ? unit with { Carrier = ship.Id } : unit).Append(ship)] }, One);

        ReplyRowEffects effects = Apply(workspace, Dismiss(mercenary));

        Assert.Equal($"production dismiss_mercenary @ {mercenary.Id}: A mercenary aboard a ship cannot be dismissed.", Assert.Single(effects.DropReasons));
    }

    [Fact]
    public void ADismissalOfAnUnknownUnitIsRefusedWithTheSharedReason()
    {
        (ConsultWorkspace workspace, _) = MercenaryStart();

        ReplyRowEffects effects = Apply(workspace, "{\"action\":\"dismiss_mercenary\",\"unitId\":\"zz-i9\"}");

        Assert.Equal("production dismiss_mercenary @ zz-i9: That unit is no longer on the map.", Assert.Single(effects.DropReasons));
    }

    [Fact]
    public void AQueueRowSetsTheQueueAndARefusedRowGivesItsReason()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        HexCell hex = start.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).First(cell => BuildRules.AvailableItems(map, start, cell).Contains(QueueItem.Infantry));
        HexCell foreign = start.Control.Where(pair => pair.Value != Owner.Of(seat) && pair.Value.Seat is not null).Select(pair => pair.Key).First();
        var workspace = new ConsultWorkspace(map, start, seat);
        string code = workspace.View.Codes.Code(hex);
        string other = workspace.View.Codes.Code(foreign);

        ReplyRowEffects effects = Apply(workspace, $"{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(code)},\"unitType\":\"infantry\",\"count\":2}},{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(other)},\"unitType\":\"infantry\",\"count\":2}}");

        Assert.Equal(1, effects.ProductionAppliedCount);
        string reason = Assert.Single(effects.DropReasons);
        Assert.StartsWith($"production set_build_queue @ {other}: ", reason, StringComparison.Ordinal);
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 2)], workspace.State.Production[hex].Queue);
    }

    [Fact]
    public void ARaiseThatTheToolRefusesGivesItsReasonAndARehireOfNobodyToo()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var workspace = new ConsultWorkspace(map, start, seat);
        string code = workspace.View.Codes.Code(map.Hexes.Keys.First());

        ReplyRowEffects effects = Apply(workspace, $"{{\"action\":\"raise_mercenaries\",\"hex\":{ReplyFixture.Q(code)},\"unitType\":\"infantry\",\"count\":1}},{{\"action\":\"rehire_mercenary\",\"unitId\":\"zz-i9\"}}");

        Assert.Equal(0, effects.ProductionAppliedCount);
        Assert.Equal(2, effects.DropReasons.Length);
        Assert.StartsWith($"production raise_mercenaries @ {code}: ", effects.DropReasons[0], StringComparison.Ordinal);
        Assert.Equal("production rehire_mercenary @ zz-i9: That unit is not a Neutral unit you can see and rehire.", effects.DropReasons[1]);
    }
}
