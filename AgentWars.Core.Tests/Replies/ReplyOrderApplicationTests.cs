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
    /// <summary>Gives the text a reply uses to name a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Reply rows and refusal texts carry the unit ID as a string.</para>
    /// <para>When to use: When a test builds a row or an expected reason.</para>
    /// <para>Expected outcome: The unit's ID as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit to name.</param>
    private static string Id(MatchUnit unit) => unit.Id.ToString();

    /// <summary>Opens a workspace and a reply context on the lift arrangement of four infantry and two ships.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a seat with land units and ships on a port, and lets a test change the state before the workspace is made.</para>
    /// <para>When to use: At the start of a test, and again when the test needs a workspace with edited units or operations.</para>
    /// <para>Expected outcome: The arrangement, a workspace for its seat, and a context of the workspace's codes and units with production off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prepare">Builds the state from the arrangement, or null to use the arrangement's own state.</param>
    /// <param name="tactical">True to read the replies as battle replies.</param>
    private static (LiftArrangement Arranged, ConsultWorkspace Workspace, ReplyContext Context) Open(Func<LiftArrangement, MatchState>? prepare = null, bool tactical = false)
    {
        LiftArrangement arranged = LiftArrangement.Build(4, 2, null);
        MatchState state = prepare?.Invoke(arranged) ?? arranged.State;
        var workspace = new ConsultWorkspace(arranged.Map, state, arranged.Seat);
        return (arranged, workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, tactical, false));
    }

    /// <summary>Reads a reply that holds the given order rows and applies its rows to the workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test state only the rows it is about.</para>
    /// <para>When to use: Once for each row under test.</para>
    /// <para>Expected outcome: What applying the rows gave: the moves, embarks, refusal reasons and the count of standing orders applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace the rows are applied to.</param>
    /// <param name="context">The context the reply is read with.</param>
    /// <param name="rows">JSON text of the entries of the orders list, separated by commas.</param>
    private static ReplyRowEffects Apply(ConsultWorkspace workspace, ReplyContext context, string rows)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"x\",\"orders\":[{rows}]}}", context)!;
        return ReplyApplication.ApplyRows(workspace, reply, context);
    }

    /// <summary>Finds a unit of the seat by its type and its place in ID order.</summary>
    /// <remarks>
    /// <para>Purpose: The arrangement has several units of a type and the tests need the same one each time.</para>
    /// <para>When to use: To pick the passengers and ships of a test.</para>
    /// <para>Expected outcome: The seat's unit of that type at the given place after sorting by ID.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the seat has fewer units of the type.</para>
    /// </remarks>
    /// <param name="workspace">The workspace that holds the units.</param>
    /// <param name="type">The type of unit.</param>
    /// <param name="index">The place in ID order, counted from 0.</param>
    private static MatchUnit Own(ConsultWorkspace workspace, UnitType type, int index) =>
        workspace.State.Units.Where(unit => unit.Owner.Seat == workspace.Seat && unit.Type == type).OrderBy(unit => unit.Id).ElementAt(index);

    /// <summary>Gives a unit as the state holds it, aboard a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The tests put passengers aboard by editing the unit's carrier.</para>
    /// <para>When to use: In the function that edits the state in Open.</para>
    /// <para>Expected outcome: A copy of the passenger with its carrier set.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the state does not hold the passenger.</para>
    /// </remarks>
    /// <param name="state">The state that holds the passenger.</param>
    /// <param name="passenger">The passenger to find in the state.</param>
    /// <param name="carrier">The carrier it is aboard.</param>
    private static MatchUnit WithCargo(MatchState state, MatchUnit passenger, MatchUnit carrier) => state.Units.First(unit => unit.Id == passenger.Id) with { Carrier = carrier.Id };

    /// <summary>Builds an operation in transit that carries one unit with one carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The reply must refuse orders for cargo that belongs to a stored operation, so the tests need such operations in the seat's memory.</para>
    /// <para>When to use: In the edit of the seat's memory in a test.</para>
    /// <para>Expected outcome: An engine-launched operation of the given method, bound for the arrangement's city from its port, with the unit and carrier given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The operation's ID.</param>
    /// <param name="method">The method of the operation.</param>
    /// <param name="arranged">The arrangement whose city, port and landing hex it uses.</param>
    /// <param name="unit">The unit that is lifted.</param>
    /// <param name="carrier">The unit that carries it.</param>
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

    /// <summary>Orders for a unit aboard a carrier of a stored operation are refused with its reason, and an embarked unit outside any operation is left alone.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a commander cannot take cargo out of a sea or air operation by giving it orders, as in the reference.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One infantry is aboard a ship of a sea operation, one aboard an aircraft of an air operation and one aboard a ship of no operation. A standing order, an explicit move, a cancel, an embark and a transport move for the first give the operation reason, store, move and embark nothing, and leave it aboard. A disembark of the second gives a reason that ends with the advice to cancel the air operation, and leaves it aboard. An explicit move of the third gives no such reason and one move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>In a battle the order rows are applied without the check for operation cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the operation check, which only a strategic consultation has, is not run in a battle.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A standing order for a unit that is aboard a ship of a stored operation, in a battle context, gives no operation refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A disembark takes the unit off its carrier and orders its move.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the one row that both unloads a unit and moves it.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The unit has no carrier afterwards, one move to the destination hex is recorded for it, and no reason is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>An explicit move of a unit that is aboard a carrier of no operation unloads it first.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a move for embarked cargo is not refused but starts by taking the unit off the carrier.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The unit has no carrier afterwards and one move is recorded for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A disembark of a unit that is not aboard is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reason a commander is given when it unloads a unit that is already on land.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One reason says the unit is not embarked, and no move is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A transport move orders the ship, and a code that is not on the map is refused after the checks of the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order of the checks of a transport move: the ship, then the destination.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A move to a hex of the map records one move for the ship. A move to an unknown code gives a reason that the destination is not on the map. A move that names a land unit as the ship gives the reason that it is not a naval unit, though its destination is also unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
