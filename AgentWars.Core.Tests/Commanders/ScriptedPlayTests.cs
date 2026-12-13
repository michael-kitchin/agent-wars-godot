using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Edits;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Tests the scripted plan that stands in for players.</summary>
/// <remarks>
/// <para>Purpose: Proves the script marches infantry only, plays legal moves and reads nothing but the view and the map.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScriptedPlayTests
{
    /// <summary>The moves of a fresh match are legal and move only infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host will not have to drop the script's rows.</para>
    /// <para>When to use: Run it after a change to the script or to the move rules.</para>
    /// <para>Expected outcome: Every move passes the edit layer's check, belongs to an infantry unit and appears once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MovesAreLegalAndInfantryOnly()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai]);
        CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(FogFixture.Map, state, new SeatId(1)), FogFixture.Map);

        Assert.NotEmpty(plan.Orders.Moves);
        Assert.All(plan.Orders.Moves, move => Assert.Null(SeatEdits.CheckMove(FogFixture.Map, state, new SeatId(1), move)));
        Assert.All(plan.Orders.Moves, move => Assert.Equal(UnitType.Infantry, move.Unit.Type));
        Assert.Equal(plan.Orders.Moves.Length, plan.Orders.Moves.Select(move => move.Unit).Distinct().Count());
    }

    /// <summary>The same view gives the same plan.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the plan does not depend on hash order or on time.</para>
    /// <para>When to use: Run it after a change to the script.</para>
    /// <para>Expected outcome: Two plans with the same moves in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SameViewGivesSamePlan()
    {
        MatchView view = MatchViewProjection.For(FogFixture.Map, FogFixture.Start([SeatKind.Ai, SeatKind.Ai]), new SeatId(2));

        Assert.Equal(ScriptedPlay.Plan(view, FogFixture.Map).Orders.Moves, ScriptedPlay.Plan(view, FogFixture.Map).Orders.Moves);
    }

    /// <summary>A seat that is out gets an empty plan.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the script does not plan for a knocked-out seat.</para>
    /// <para>When to use: Run it after a change to the script.</para>
    /// <para>Expected outcome: The empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KnockedOutSeatPlansNothing()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai]);
        MatchState out1 = state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(1, null, []) });

        CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(FogFixture.Map, out1, new SeatId(1)), FogFixture.Map);

        Assert.Same(CommanderPlan.Empty, plan);
    }
}
