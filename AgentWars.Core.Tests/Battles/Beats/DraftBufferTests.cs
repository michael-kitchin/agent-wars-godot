using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The contract cases of the buffered plan of the opposing party after a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's post-beat merge tests: what counts as an order, what counts as a decision, what is kept and when the buffer is cleared. The case that maps a request's order arrays into a plan payload is about the reference's IPC shape and has no counterpart.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DraftBufferTests
{
    /// <summary>A plan with one march.</summary>
    private static readonly BeatOrders March = BeatOrders.None with { Moves = [new BeatMove(new SubUnitId(new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 1), 1), HexCell.Parse("8496ab5ffffffff"))] };

    /// <summary>No draft and an empty draft hold no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that is false for null, undefined and all-empty payloads.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoDraftAndAnEmptyDraftHoldNoOrders()
    {
        Assert.False(BeatOrders.None.HasAnyOrders);
        Assert.False(BeatOrders.IsDecided(null));
    }

    /// <summary>A draft with any list filled holds orders.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that is true when any list is not empty.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADraftWithAnyListFilledHoldsOrders()
    {
        BeatOrders fire = BeatOrders.None with { Ranged = [new BeatFire(March.Moves[0].Unit, March.Moves[0].To)] };

        Assert.True(March.HasAnyOrders);
        Assert.True(fire.HasAnyOrders);
    }

    /// <summary>A flag to leave with no orders is a stored decision.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case where the flag alone does not start another consultation.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFlagToLeaveWithNoOrdersIsAStoredDecision()
    {
        BeatOrders exit = BeatOrders.None with { ExitBattle = true };

        Assert.True(BeatOrders.IsDecided(exit));
        Assert.False(BeatOrders.IsDecided(BeatOrders.None));
        Assert.Equal((exit, false), BeatOrders.NextDraftAfter(exit));
    }

    /// <summary>A decided plan is kept and anything else starts the next consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the plan that came back after a beat.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADecidedPlanIsKeptAndAnythingElseStartsTheNextConsultation()
    {
        Assert.Equal((March, false), BeatOrders.NextDraftAfter(March));
        Assert.Equal((null, true), BeatOrders.NextDraftAfter(null));
        Assert.Equal((null, true), BeatOrders.NextDraftAfter(BeatOrders.None));
    }

    /// <summary>A consumed draft is cleared so its marches are not applied again.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the buffer after a beat consumed a draft.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AConsumedDraftIsClearedFromItsBuffer()
    {
        Assert.True(BeatOrders.ClearsBufferAfterConsume(true));
        Assert.False(BeatOrders.ClearsBufferAfterConsume(false));
    }
}
