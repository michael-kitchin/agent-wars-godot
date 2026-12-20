using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Tests that a model's passenger leaves its ship only when its move is allowed.</summary>
/// <remarks>
/// <para>Purpose: The rows of a reply take a unit off its carrier as they are read, and a unit whose move is then refused goes back aboard. The reference left it in the water beside its ship.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A refused move, a refused disembark and a hold at sea put the unit back, and an accepted move, a hold on a coast and a battle reply leave it ashore.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RefusedLandingsTests
{
    private static readonly ReplyGates Gates = new(true, true, false);

    private sealed record Board(ConsultWorkspace Workspace, ReplyContext Context, UnitId Ship, UnitId Passenger);

    private static Board Open(HexCell shipCell)
    {
        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, shipCell), (2, UnitType.Infantry, 1, shipCell)]);
        UnitId ship = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId passenger = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == passenger ? unit with { Carrier = ship } : unit)] };
        var workspace = new ConsultWorkspace(CargoBoard.Map(), state, new SeatId(2));
        return new Board(workspace, new ReplyContext(workspace.View.Codes, workspace.View.Units, false, true), ship, passenger);
    }

    private static string Move(Board board, HexCell to) =>
        $"{{\"action\":\"explicit_move\",\"unitId\":\"{board.Passenger}\",\"destination\":\"{board.Workspace.View.Codes.Code(to)}\"}}";

    private static string Disembark(Board board, HexCell to) =>
        $"{{\"action\":\"disembark\",\"unitId\":\"{board.Passenger}\",\"destination\":\"{board.Workspace.View.Codes.Code(to)}\"}}";

    private static ReplyOutcome Run(Board board, params string[] rows)
    {
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"plan\",\"propaganda\":\"hold\",\"orders\":[{string.Join(',', rows)}]}}", board.Context)!;
        ReplyRowEffects effects = ReplyApplication.ApplyRows(board.Workspace, reply, board.Context);
        ReplyChoices choices = ReplyApplication.ApplyChoices(board.Workspace, reply, effects, Gates);
        return ReplyOrders.Build(board.Workspace, reply, effects, choices, Gates);
    }

    private static UnitId? CarrierOf(Board board) => board.Workspace.State.Units.First(unit => unit.Id == board.Passenger).Carrier;

    /// <summary>A move that is refused puts the unit back on its ship.</summary>
    /// <remarks>
    /// <para>Purpose: The central case: a move onto water is refused for infantry.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit is aboard the same ship and no move is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedMovePutsTheUnitBackAboard()
    {
        Board board = Open(CargoBoard.Coast);

        ReplyOutcome outcome = Run(board, Move(board, CargoBoard.OpenWater));

        Assert.Equal(board.Ship, CarrierOf(board));
        Assert.Empty(outcome.Orders.Moves);
        Assert.NotEmpty(outcome.DropReasons);
    }

    /// <summary>A move that is accepted leaves the unit ashore.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the fix keeps the working case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit has no carrier and its move is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAcceptedMoveLeavesTheUnitAshore()
    {
        Board board = Open(CargoBoard.Coast);

        ReplyOutcome outcome = Run(board, Move(board, CargoBoard.Inland));

        Assert.Null(CarrierOf(board));
        Assert.Single(outcome.Orders.Moves);
    }

    /// <summary>A refused row followed by an accepted one for the same unit leaves it ashore, and the other order puts it back.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps the last row of a unit, so the decision is made after every row was read and never inside the loop.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Refused then accepted: ashore with one move. Accepted then refused: aboard with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastRowOfAUnitDecidesWhetherItStaysAshore()
    {
        Board refusedFirst = Open(CargoBoard.Coast);
        Run(refusedFirst, Move(refusedFirst, CargoBoard.OpenWater), Move(refusedFirst, CargoBoard.Inland));
        Assert.Null(CarrierOf(refusedFirst));

        Board acceptedFirst = Open(CargoBoard.Coast);
        ReplyOutcome outcome = Run(acceptedFirst, Move(acceptedFirst, CargoBoard.Inland), Move(acceptedFirst, CargoBoard.OpenWater));
        Assert.Equal(acceptedFirst.Ship, CarrierOf(acceptedFirst));
        Assert.Empty(outcome.Orders.Moves);
    }

    /// <summary>A disembark row whose destination is refused puts the unit back.</summary>
    /// <remarks>
    /// <para>Purpose: A disembark takes the unit off like a move does, and its move is checked the same way.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A disembark onto water leaves the unit aboard. A disembark onto land leaves it ashore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedDisembarkPutsTheUnitBackAboard()
    {
        Board refused = Open(CargoBoard.Coast);
        Run(refused, Disembark(refused, CargoBoard.OpenWater));
        Assert.Equal(refused.Ship, CarrierOf(refused));

        Board allowed = Open(CargoBoard.Coast);
        Run(allowed, Disembark(allowed, CargoBoard.Inland));
        Assert.Null(CarrierOf(allowed));
    }

    /// <summary>A hold on the unit's own hex unloads it only where unloading is legal.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule as the plan of an engine commander: on a coast the unit goes ashore, in open water it stays aboard.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ashore on the coast and aboard at sea, with no move in either case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHoldUnloadsTheUnitOnlyWhereUnloadingIsLegal()
    {
        Board coast = Open(CargoBoard.Coast);
        Assert.Empty(Run(coast, Move(coast, CargoBoard.Coast)).Orders.Moves);
        Assert.Null(CarrierOf(coast));

        Board sea = Open(CargoBoard.OpenWater);
        Assert.Empty(Run(sea, Move(sea, CargoBoard.OpenWater)).Orders.Moves);
        Assert.Equal(sea.Ship, CarrierOf(sea));
    }

    /// <summary>A reply read for a battle notes no landing and behaves as before.</summary>
    /// <remarks>
    /// <para>Purpose: The correction is for strategic replies only.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The effects list no landing and the unit is taken off its carrier as it always was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleReplyNotesNoLandings()
    {
        Board board = Open(CargoBoard.Coast);
        var context = new ReplyContext(board.Workspace.View.Codes, board.Workspace.View.Units, true, false);
        ParsedReply reply = ReplyReader.Read($"{{\"strategy\":\"plan\",\"propaganda\":\"hold\",\"orders\":[{Move(board, CargoBoard.OpenWater)}]}}", context)!;

        ReplyRowEffects effects = ReplyApplication.ApplyRows(board.Workspace, reply, context);

        Assert.Empty(effects.Landings);
        Assert.Null(CarrierOf(board));
    }
}
