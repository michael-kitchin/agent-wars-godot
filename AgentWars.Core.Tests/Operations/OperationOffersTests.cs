using AgentWars.Core.Operations;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the decision on a standing operation offer, ported from the reference's offer tests.</summary>
/// <remarks>
/// <para>Purpose: Proves when the engine asks the commander and when it launches.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationOffersTests
{
    /// <summary>No candidate clears the offer.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the empty case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No launch, no consultation and an empty offer.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoCandidateClearsTheOfferAndDoesNotLaunch()
    {
        OperationOfferDecision decision = OperationOffers.Decide(5, false, false, new OperationOffer(3, 4));

        Assert.False(decision.Launch);
        Assert.False(decision.Consult);
        Assert.Equal(OperationOffer.Empty, decision.Offer);
    }

    /// <summary>A defended menu consults once and never starts the launch clock.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the defended case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One consultation on the first turn and none after.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADefendedMenuConsultsOnceAndNeverStartsTheLaunchClock()
    {
        OperationOfferDecision first = OperationOffers.Decide(5, true, false, OperationOffer.Empty);
        OperationOfferDecision again = OperationOffers.Decide(6, true, false, first.Offer);

        Assert.False(first.Launch);
        Assert.True(first.Consult);
        Assert.Equal(new OperationOffer(5, null), first.Offer);
        Assert.False(again.Launch);
        Assert.False(again.Consult);
        Assert.Equal(new OperationOffer(5, null), again.Offer);
    }

    /// <summary>An undefended row waits a turn and then launches once.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the clear case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A consultation on the first turn, nothing on the same turn again, and a launch on the next turn.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnUndefendedRowWaitsOneTurnThenLaunchesOnce()
    {
        OperationOfferDecision opened = OperationOffers.Decide(5, true, true, OperationOffer.Empty);
        OperationOfferDecision held = OperationOffers.Decide(5, true, true, opened.Offer);
        OperationOfferDecision due = OperationOffers.Decide(6, true, true, opened.Offer);

        Assert.False(opened.Launch);
        Assert.True(opened.Consult);
        Assert.Equal(new OperationOffer(5, 5), opened.Offer);
        Assert.False(held.Launch);
        Assert.False(held.Consult);
        Assert.True(due.Launch);
        Assert.False(due.Consult);
        Assert.Equal(new OperationOffer(5, null), due.Offer);
    }

    /// <summary>A gap with no undefended row clears the launch clock.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the gap case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No launch, and the clear turn is gone.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AGapWithNoUndefendedRowClearsTheLaunchClock()
    {
        OperationOfferDecision decision = OperationOffers.Decide(6, true, false, new OperationOffer(4, 4));

        Assert.False(decision.Launch);
        Assert.Equal(new OperationOffer(4, null), decision.Offer);
    }
}
