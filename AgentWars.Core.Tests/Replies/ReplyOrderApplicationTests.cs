using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Operations;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Applies the order rows of a reply to a workspace, as the reference does while it reads them.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of operation cargo, embarked units and standing orders in a reply.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyOrderApplicationTests
{
    private static string Id(MatchUnit unit) => unit.Id.ToString();

    private static (LiftArrangement Arranged, ConsultWorkspace Workspace, ReplyContext Context) Open(Func<LiftArrangement, MatchState>? prepare = null, bool tactical = false)
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        MatchState state = prepare?.Invoke(arranged) ?? arranged.State;
        var workspace = new ConsultWorkspace(arranged.Map, state, arranged.Seat);
        return (arranged, workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, tactical, false));
    }

    private static ReplyRowEffects Apply(ConsultWorkspace workspace, ReplyContext context, string rows)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"x\",\"orders\":[{rows}]}}", context)!;
        return ReplyApplication.ApplyRows(workspace, reply, context);
    }

    private static MatchUnit Own(ConsultWorkspace workspace, UnitType type, int index) =>
        workspace.State.Units.Where(unit => unit.Owner.Seat == workspace.Seat && unit.Type == type).OrderBy(unit => unit.Id).ElementAt(index);

    private static MatchUnit WithCargo(MatchState state, MatchUnit passenger, MatchUnit carrier) => state.Units.First(unit => unit.Id == passenger.Id) with { Carrier = carrier.Id };

    private static Operation Stored(string id, OperationMethod method, LiftArrangement arranged, UnitId unit, UnitId carrier) => new()
    {
        Id = id,
        Method = method,
        Objective = arranged.City,
        Muster = arranged.Port,
        Landing = arranged.InfantryHex,
        Units = [unit],
        Carriers = [carrier],
        Phase = OperationPhase.Transit,
        Source = OperationSource.Engine,
        LaunchedTurn = 1,
        PhaseTurn = 1,
    };

    [Fact]
    public void OrdersForOperationCargoAreRefusedAndOtherEmbarkedUnitsAreLeftAlone()
    {
        (LiftArrangement arranged, ConsultWorkspace probe, _) = Open();
        MatchUnit u1 = Own(probe, UnitType.Infantry, 0);
        MatchUnit u3 = Own(probe, UnitType.Infantry, 1);
        MatchUnit u4 = Own(probe, UnitType.Infantry, 2);
        MatchUnit s1 = Own(probe, UnitType.Naval, 0);
        MatchUnit s2 = Own(probe, UnitType.Naval, 1);
        MatchUnit a1 = LiftArrangement.Placed(probe.State.Seats.First(seat => seat.Id == arranged.Seat), UnitType.Air, 700, arranged.InfantryHex);
        (_, ConsultWorkspace workspace, ReplyContext context) = Open(lifted =>
        {
            MatchState state = lifted.State with { Units = lifted.State.Units.Add(a1) };
            state = state with { Units = [.. state.Units.Select(unit => unit.Id == u1.Id ? WithCargo(state, u1, s1) : unit.Id == u3.Id ? WithCargo(state, u3, a1) : unit.Id == u4.Id ? WithCargo(state, u4, s2) : unit)] };
            return state.WithSeat(lifted.Seat, seat => seat with { Memory = seat.Memory with { Operations = [Stored("sea-1", OperationMethod.Sea, lifted, u1.Id, s1.Id), Stored("air-1", OperationMethod.Air, lifted, u3.Id, a1.Id)] } });
        });
        string destination = ReplyFixture.Q(workspace.View.Codes.Code(arranged.InfantryHex));
        string seaPrefix = $"operations order dropped: {Id(u1)} is aboard {Id(s1)} in";

        ReplyRowEffects assigned = Apply(workspace, context, $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(Id(u1))},\"order\":{{\"type\":\"march\",\"destination\":{destination}}}}}");
        Assert.Single(assigned.DropReasons, reason => reason.StartsWith(seaPrefix, StringComparison.Ordinal));
        Assert.Equal(0, assigned.AppliedStandingOrderCount);
        Assert.False(workspace.State.StandingOrders.ContainsKey(u1.Id));

        ReplyRowEffects moved = Apply(workspace, context, $"{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(Id(u1))},\"destination\":{destination}}}");
        Assert.Contains(moved.DropReasons, reason => reason.StartsWith(seaPrefix, StringComparison.Ordinal));
        Assert.Empty(moved.Moves);
        Assert.Equal(s1.Id, Own(workspace, UnitType.Infantry, 0).Carrier);

        ReplyRowEffects dropped = Apply(workspace, context, $"{{\"action\":\"disembark\",\"unitId\":{ReplyFixture.Q(Id(u3))},\"destination\":{destination}}}");
        Assert.Contains(dropped.DropReasons, reason => reason.EndsWith($"To take it out, cancel air-1.", StringComparison.Ordinal));
        Assert.Equal(a1.Id, workspace.State.Units.First(unit => unit.Id == u3.Id).Carrier);

        ReplyRowEffects outsider = Apply(workspace, context, $"{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(Id(u4))},\"destination\":{destination}}}");
        Assert.DoesNotContain(outsider.DropReasons, reason => reason.StartsWith("operations order dropped", StringComparison.Ordinal));
        Assert.Single(outsider.Moves);

        foreach (string action in new[] { "cancel_order", "embark", "transport_move" })
        {
            string unit = ReplyFixture.Q(Id(u1));
            string ship = ReplyFixture.Q(Id(s1));
            string row = action switch
            {
                "cancel_order" => $"{{\"action\":\"{action}\",\"unitId\":{unit}}}",
                "embark" => $"{{\"action\":\"{action}\",\"unitId\":{unit},\"navalUnitId\":{ship}}}",
                _ => $"{{\"action\":\"{action}\",\"unitId\":{unit},\"navalUnitId\":{ship},\"destination\":{destination}}}",
            };
            ReplyRowEffects result = Apply(workspace, context, row);
            Assert.Contains(result.DropReasons, reason => reason.StartsWith(seaPrefix, StringComparison.Ordinal) && reason.Contains($"give {Id(s1)} a standing order of your own", StringComparison.Ordinal));
            Assert.Equal(0, result.AppliedStandingOrderCount);
            Assert.Empty(result.Moves);
            Assert.Empty(result.Embarks);
        }

        Assert.Equal(s1.Id, workspace.State.Units.First(unit => unit.Id == u1.Id).Carrier);
    }

    [Fact]
    public void ABattleDoesNotLookUpCargo()
    {
        (LiftArrangement arranged, ConsultWorkspace probe, _) = Open();
        MatchUnit u1 = Own(probe, UnitType.Infantry, 0);
        MatchUnit s1 = Own(probe, UnitType.Naval, 0);
        (_, ConsultWorkspace workspace, ReplyContext context) = Open(
            lifted => (lifted.State with { Units = [.. lifted.State.Units.Select(unit => unit.Id == u1.Id ? unit with { Carrier = s1.Id } : unit)] })
                .WithSeat(lifted.Seat, seat => seat with { Memory = seat.Memory with { Operations = [Stored("sea-1", OperationMethod.Sea, lifted, u1.Id, s1.Id)] } }),
            tactical: true);

        ReplyRowEffects effects = Apply(workspace, context, $"{{\"action\":\"assign_order\",\"unitId\":{ReplyFixture.Q(Id(u1))},\"order\":{{\"type\":\"march\",\"destination\":{ReplyFixture.Q(workspace.View.Codes.Code(arranged.City))}}}}}");

        Assert.DoesNotContain(effects.DropReasons, reason => reason.StartsWith("operations order dropped", StringComparison.Ordinal));
    }

    [Fact]
    public void ADisembarkClearsTheCargoAndGivesAMove()
    {
        (LiftArrangement arranged, ConsultWorkspace probe, _) = Open();
        MatchUnit land = Own(probe, UnitType.Infantry, 0);
        MatchUnit ship = Own(probe, UnitType.Naval, 0);
        (_, ConsultWorkspace workspace, ReplyContext context) = Open(lifted => lifted.State with { Units = [.. lifted.State.Units.Select(unit => unit.Id == land.Id ? unit with { Carrier = ship.Id } : unit)] });
        string code = workspace.View.Codes.Code(arranged.InfantryHex);

        ReplyRowEffects effects = Apply(workspace, context, $"{{\"action\":\"disembark\",\"unitId\":{ReplyFixture.Q(Id(land))},\"destination\":{ReplyFixture.Q(code)}}}");

        Assert.Null(workspace.State.Units.First(unit => unit.Id == land.Id).Carrier);
        UnitCellRow move = Assert.Single(effects.Moves);
        Assert.Equal(Id(land), move.Unit);
        Assert.Equal(arranged.InfantryHex, move.Cell);
        Assert.Empty(effects.DropReasons);
    }

    [Fact]
    public void AnExplicitMoveOfEmbarkedCargoDebarksItFirst()
    {
        (LiftArrangement arranged, ConsultWorkspace probe, _) = Open();
        MatchUnit land = Own(probe, UnitType.Infantry, 0);
        MatchUnit ship = Own(probe, UnitType.Naval, 0);
        (_, ConsultWorkspace workspace, ReplyContext context) = Open(lifted => lifted.State with { Units = [.. lifted.State.Units.Select(unit => unit.Id == land.Id ? unit with { Carrier = ship.Id } : unit)] });
        string code = workspace.View.Codes.Code(arranged.InfantryHex);

        ReplyRowEffects effects = Apply(workspace, context, $"{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(Id(land))},\"destination\":{ReplyFixture.Q(code)}}}");

        Assert.Null(workspace.State.Units.First(unit => unit.Id == land.Id).Carrier);
        Assert.Equal(Id(land), Assert.Single(effects.Moves).Unit);
    }

    [Fact]
    public void ADisembarkOfAUnitThatIsNotAboardIsRefused()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context) = Open();
        MatchUnit land = Own(workspace, UnitType.Infantry, 0);
        string code = workspace.View.Codes.Code(arranged.InfantryHex);

        ReplyRowEffects effects = Apply(workspace, context, $"{{\"action\":\"disembark\",\"unitId\":{ReplyFixture.Q(Id(land))},\"destination\":{ReplyFixture.Q(code)}}}");

        Assert.Equal($"disembark {Id(land)}: unit is not embarked", Assert.Single(effects.DropReasons));
        Assert.Empty(effects.Moves);
    }

    [Fact]
    public void ATransportMoveMovesTheShipAndRefusesACodeThatIsNotOnTheMapAfterTheCarrierChecks()
    {
        (LiftArrangement arranged, ConsultWorkspace workspace, ReplyContext context) = Open();
        MatchUnit land = Own(workspace, UnitType.Infantry, 0);
        MatchUnit ship = Own(workspace, UnitType.Naval, 0);
        string unit = ReplyFixture.Q(Id(land));
        string code = ReplyFixture.Q(workspace.View.Codes.Code(arranged.ShipHex));
        string missingCode = ReplyFixture.UnusedCodeIn(workspace.View.Codes);
        string missing = ReplyFixture.Q(missingCode);

        ReplyRowEffects moved = Apply(workspace, context, $"{{\"action\":\"transport_move\",\"unitId\":{unit},\"navalUnitId\":{ReplyFixture.Q(Id(ship))},\"destination\":{code}}}");
        ReplyRowEffects notOnMap = Apply(workspace, context, $"{{\"action\":\"transport_move\",\"unitId\":{unit},\"navalUnitId\":{ReplyFixture.Q(Id(ship))},\"destination\":{missing}}}");
        ReplyRowEffects notNaval = Apply(workspace, context, $"{{\"action\":\"transport_move\",\"unitId\":{unit},\"navalUnitId\":{ReplyFixture.Q(Id(land))},\"destination\":{missing}}}");

        Assert.Equal(Id(ship), Assert.Single(moved.Moves).Unit);
        Assert.Equal($"transport_move {Id(land)}: destination {missingCode} is not on this map", Assert.Single(notOnMap.DropReasons));
        Assert.Equal($"transport_move {Id(land)}: {Id(land)} is not a naval unit", Assert.Single(notNaval.DropReasons));
    }
}
