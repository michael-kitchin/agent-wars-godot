using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the limits on how many agreements a commander may hold.</summary>
/// <remarks>
/// <para>Purpose: Checks the limits on how many agreements a commander may hold.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementCapRules.test.ts</c> and the caps for one to five other sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementCapRulesTests
{
    /// <summary>The first partner seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId A = new(3);

    /// <summary>The second partner seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId B = new(1);

    /// <summary>Builds the limits of one case.</summary>
    /// <remarks>
    /// <para>Purpose: Each case overrides only the kinds it checks.</para>
    /// <para>When to use: In the cap and choice cases.</para>
    /// <para>Expected outcome: A cap of 3 for every other kind, and one-per-side only for the kinds named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="caps">The caps to replace.</param>
    /// <param name="onePerSide">The one-per-side kinds.</param>
    private static AgreementLimitSet Limits(AgreementCaps? caps = null, params AgreementKind[] onePerSide) =>
        new(caps ?? AgreementCapRules.Caps(AgreementOptionsText.UnlimitedOptions, 3), onePerSide.ToHashSet());

    /// <summary>Builds the caps of three other sides with some values replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from three partners for each kind.</para>
    /// <para>When to use: In the cap and choice cases.</para>
    /// <para>Expected outcome: The caps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nonAggression">The cap of non-aggression, or null to keep 3.</param>
    /// <param name="ceasefire">The cap of ceasefire in place, or null to keep 3.</param>
    private static AgreementCaps Caps(int? nonAggression = null, int? ceasefire = null) =>
        AgreementCapRules.Caps(AgreementOptionsText.UnlimitedOptions, 3) with { NonAggression = nonAggression ?? 3, CeasefireInPlace = ceasefire ?? 3 };

    /// <summary>Builds one open agreement row for the re-check.</summary>
    /// <remarks>
    /// <para>Purpose: The re-check reads only the number, kind, other side and start turn.</para>
    /// <para>When to use: In the close cases.</para>
    /// <para>Expected outcome: A non-aggression row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The number.</param>
    /// <param name="partner">The partner.</param>
    /// <param name="startTurn">The first turn.</param>
    private static AgreementCapRow Row(int id, SeatId partner, int startTurn) => new(id, AgreementKind.NonAggression, partner, startTurn);

    /// <summary>Lists the closures in number order.</summary>
    /// <remarks>
    /// <para>Purpose: The cases compare plain pairs.</para>
    /// <para>When to use: In the close cases.</para>
    /// <para>Expected outcome: One number and cause for each row to close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    /// <param name="limits">The limits.</param>
    private static (int Id, AgreementCloseCause Cause)[] Closed(AgreementCapRow[] rows, AgreementLimitSet limits) =>
        [.. AgreementCapRules.CloseCauses(rows, limits).OrderBy(closure => closure.Id).Select(closure => (closure.Id, closure.Cause))];

    /// <summary>Builds one new entry request.</summary>
    /// <remarks>
    /// <para>Purpose: Each request differs by position, kind and side.</para>
    /// <para>When to use: In the choice cases.</para>
    /// <para>Expected outcome: An entry that repeats nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The position.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="partner">The partner.</param>
    private static NewAgreementRequest Request(int index, AgreementKind kind, SeatId partner) => new(index, kind, partner, $"entry {index}", false);

    /// <summary>Runs the choice with a fixed draw.</summary>
    /// <remarks>
    /// <para>Purpose: A tie is broken by the draw, so each case names it.</para>
    /// <para>When to use: In the choice cases.</para>
    /// <para>Expected outcome: The allowed positions, ascending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="requests">The requests.</param>
    /// <param name="limits">The limits.</param>
    /// <param name="held">The partners that hold each kind.</param>
    /// <param name="open">The open agreements of each partner.</param>
    /// <param name="draw">The draw.</param>
    private static int[] Choose(NewAgreementRequest[] requests, AgreementLimitSet limits, Dictionary<AgreementKind, IReadOnlySet<SeatId>>? held = null, Dictionary<SeatId, int>? open = null, double draw = 0) =>
        [.. NewAgreementChoice.Choose(requests, held ?? [], open ?? [], limits, () => draw).Order()];

    /// <summary>The cap follows the allowance and the number of other sides.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementCapRules.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each row of the table gives its cap.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCapFollowsTheAllowanceAndTheNumberOfOtherSides()
    {
        (AgreementKind Kind, AgreementAllowance Allowance, int Others, int Cap)[] table =
        [
            (AgreementKind.NonAggression, AgreementAllowance.Off, 3, 0),
            (AgreementKind.NonAggression, AgreementAllowance.Exclusive, 3, 1),
            (AgreementKind.NonAggression, AgreementAllowance.Exclusive, 1, 0),
            (AgreementKind.NonAggression, AgreementAllowance.Limited, 3, 2),
            (AgreementKind.NonAggression, AgreementAllowance.Limited, 2, 1),
            (AgreementKind.NonAggression, AgreementAllowance.Limited, 1, 0),
            (AgreementKind.NonAggression, AgreementAllowance.Unlimited, 3, 3),
            (AgreementKind.NonAggression, AgreementAllowance.Unlimited, 1, 1),
            (AgreementKind.NonAggression, AgreementAllowance.Unlimited, 0, 0),
            (AgreementKind.JointAction, AgreementAllowance.Unlimited, 1, 0),
            (AgreementKind.JointAction, AgreementAllowance.Unlimited, 2, 2),
        ];
        foreach ((AgreementKind kind, AgreementAllowance allowance, int others, int cap) in table)
        {
            Assert.Equal(cap, AgreementCapRules.PartnerCap(kind, allowance, others));
        }
    }

    /// <summary>The caps for one to five other sides follow each allowance.</summary>
    /// <remarks>
    /// <para>Purpose: New: the whole table, for every kind that is not a joint action, and for a joint action.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Off is 0, exclusive 1 from two sides, limited one less than the sides from two sides, unlimited the number of sides, and a joint action needs two.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCapsForOneToFiveOtherSidesFollowTheTableOfTheRules()
    {
        for (int others = 1; others <= 5; others++)
        {
            foreach (AgreementKind kind in AgreementNames.Kinds)
            {
                int none = kind == AgreementKind.JointAction && others < 2 ? 1 : 0;
                Assert.Equal(0, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Off, others));
                Assert.Equal(others >= 2 ? 1 : 0, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Exclusive, others));
                Assert.Equal(others >= 2 ? others - 1 : 0, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Limited, others));
                Assert.Equal(none == 1 ? 0 : others, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Unlimited, others));
            }
        }
    }

    /// <summary>With one other side a joint action is not available.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The other four kinds are listed in the order of the reference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithOneOtherSideAJointActionIsNotAvailable()
    {
        Assert.Equal(
            [AgreementKind.NonAggression, AgreementKind.CeasefireInPlace, AgreementKind.NoEntryZone, AgreementKind.InformationSharing],
            AgreementCapRules.AvailableKinds(AgreementCapRules.Caps(AgreementOptionsText.UnlimitedOptions, 1)));
    }

    /// <summary>Only exclusive and limited kinds keep one agreement per side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ceasefire in place and the no-entry zone.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnlyExclusiveAndLimitedKindsKeepOneAgreementPerSide()
    {
        var options = new AgreementOptions(AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Limited, AgreementAllowance.Unlimited, AgreementAllowance.Unlimited);

        Assert.Equal([AgreementKind.CeasefireInPlace, AgreementKind.NoEntryZone], AgreementCapRules.OnePerSideKinds(options).Order());
    }

    /// <summary>Past the cap the older partner is closed as not allowed, and a tie keeps the higher number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The row of the older partner is closed, and with equal turns the lower number.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PastTheCapTheOlderPartnerIsClosedAsNotAllowedAndATieKeepsTheHigherNumber()
    {
        AgreementLimitSet oneSlot = Limits(Caps(nonAggression: 1));

        Assert.Equal([(1, AgreementCloseCause.NotAllowed)], Closed([Row(1, A, 3), Row(2, B, 5)], oneSlot));
        Assert.Equal([(1, AgreementCloseCause.NotAllowed)], Closed([Row(2, B, 5), Row(1, A, 5)], oneSlot));
    }

    /// <summary>Rows with one partner count once, and one-per-side closes a kept partner's older row as replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Without one-per-side only the other partner closes. With it the older row of the kept partner is replaced.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void RowsWithOnePartnerCountOnceAndOnePerSideClosesAKeptPartnersOlderRowAsReplaced()
    {
        AgreementCapRow[] rows = [Row(1, A, 2), Row(2, B, 5), Row(3, A, 8)];

        Assert.Equal([(2, AgreementCloseCause.NotAllowed)], Closed(rows, Limits(Caps(nonAggression: 1))));
        Assert.Equal([(1, AgreementCloseCause.Replaced), (2, AgreementCloseCause.NotAllowed)], Closed(rows, Limits(Caps(nonAggression: 1), AgreementKind.NonAggression)));
    }

    /// <summary>Every row of a partner past the cap is not allowed, even under one-per-side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both rows of the older partner close as not allowed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryRowOfAPartnerPastTheCapIsNotAllowedEvenUnderOnePerSide()
    {
        AgreementCapRow[] rows = [Row(1, A, 2), Row(2, A, 3), Row(3, B, 8)];

        Assert.Equal([(1, AgreementCloseCause.NotAllowed), (2, AgreementCloseCause.NotAllowed)], Closed(rows, Limits(Caps(nonAggression: 1), AgreementKind.NonAggression)));
    }

    /// <summary>A cap of zero closes every row of the kind, and a kind under its cap closes none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three closures, then none.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACapOfZeroClosesEveryRowOfTheKindAndAKindUnderItsCapClosesNone()
    {
        AgreementCapRow[] rows = [Row(1, A, 2), Row(2, B, 5), Row(3, A, 8)];

        Assert.Equal([(1, AgreementCloseCause.NotAllowed), (2, AgreementCloseCause.NotAllowed), (3, AgreementCloseCause.NotAllowed)], Closed(rows, Limits(Caps(nonAggression: 0), AgreementKind.NonAggression)));
        Assert.Empty(Closed(rows, Limits(Caps(nonAggression: 2))));
    }

    /// <summary>New partners that fit are all accepted.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both positions.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NewPartnersThatFitAreAllAccepted()
    {
        NewAgreementRequest[] requests = [Request(0, AgreementKind.NonAggression, A), Request(1, AgreementKind.NonAggression, B)];

        Assert.Equal([0, 1], Choose(requests, Limits(Caps(nonAggression: 2))));
    }

    /// <summary>One of two equally good partners is picked by the draw.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ninth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A low draw and a high draw pick one each, and not the same one.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OneOfTwoEquallyGoodPartnersIsPickedByTheDraw()
    {
        NewAgreementRequest[] requests = [Request(0, AgreementKind.NonAggression, A), Request(1, AgreementKind.NonAggression, B)];

        int[] low = Choose(requests, Limits(Caps(nonAggression: 1)), draw: 0);
        int[] high = Choose(requests, Limits(Caps(nonAggression: 1)), draw: 0.99);

        Assert.Single(low);
        Assert.Single(high);
        Assert.NotEqual(low[0], high[0]);
    }

    /// <summary>A held partner is accepted when no slot is free, and a new one is not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the held partner's position.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHeldPartnerIsAcceptedWhenNoSlotIsFreeAndANewOneIsNot()
    {
        NewAgreementRequest[] requests = [Request(0, AgreementKind.NonAggression, A), Request(1, AgreementKind.NonAggression, B)];
        Dictionary<AgreementKind, IReadOnlySet<SeatId>> held = new() { [AgreementKind.NonAggression] = new HashSet<SeatId> { A } };

        Assert.Equal([0], Choose(requests, Limits(Caps(nonAggression: 1)), held));
    }

    /// <summary>A kind with a cap of zero accepts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eleventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No position.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AKindWithACapOfZeroAcceptsNothing()
    {
        Assert.Empty(Choose([Request(0, AgreementKind.NonAggression, A)], Limits(Caps(nonAggression: 0))));
    }

    /// <summary>The pick that records the most agreements wins.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twelfth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With either end of the draw, the information entry and the other side's pact are allowed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ThePickThatRecordsTheMostAgreementsWins()
    {
        NewAgreementRequest[] requests = [Request(0, AgreementKind.InformationSharing, A), Request(1, AgreementKind.NonAggression, A), Request(2, AgreementKind.NonAggression, B)];
        AgreementLimitSet oneSlot = Limits(Caps(nonAggression: 1), AgreementKind.NonAggression);
        Dictionary<SeatId, int> open = new() { [A] = AgreementLimits.MaxOpenPerSide - 1 };

        foreach (double draw in new[] { 0, 0.99 })
        {
            Assert.Equal([0, 2], Choose(requests, oneSlot, open: open, draw: draw));
        }
    }

    /// <summary>Kinds that share the room of two nearly full sides are split between them.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the thirteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With either end of the draw, one pact and one ceasefire are allowed and with different sides.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void KindsThatShareTheRoomOfTwoNearlyFullSidesAreSplitBetweenThem()
    {
        NewAgreementRequest[] requests =
        [
            Request(0, AgreementKind.NonAggression, A),
            Request(1, AgreementKind.NonAggression, B),
            Request(2, AgreementKind.CeasefireInPlace, A),
            Request(3, AgreementKind.CeasefireInPlace, B),
        ];
        AgreementLimitSet oneEach = Limits(Caps(nonAggression: 1, ceasefire: 1), AgreementKind.NonAggression, AgreementKind.CeasefireInPlace);
        Dictionary<SeatId, int> open = new() { [A] = AgreementLimits.MaxOpenPerSide - 1, [B] = AgreementLimits.MaxOpenPerSide - 1 };

        foreach (double draw in new[] { 0, 0.99 })
        {
            NewAgreementRequest[] picked = [.. Choose(requests, oneEach, open: open, draw: draw).Select(index => requests[index])];
            Assert.Equal([AgreementKind.NonAggression, AgreementKind.CeasefireInPlace], picked.Select(entry => entry.Kind));
            Assert.NotEqual(picked[0].Counterpart, picked[1].Counterpart);
        }
    }

    /// <summary>A repeat and a copy of one entry use no extra room.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A low draw lets side A have the pact, a high draw lets side B have it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARepeatAndACopyOfOneEntryUseNoExtraRoom()
    {
        NewAgreementRequest[] requests =
        [
            new(0, AgreementKind.InformationSharing, A, "same", false),
            new(1, AgreementKind.InformationSharing, A, "same", false),
            new(2, AgreementKind.InformationSharing, A, "old", true),
            Request(3, AgreementKind.NonAggression, A),
            Request(4, AgreementKind.NonAggression, B),
        ];
        AgreementLimitSet oneSlot = Limits(Caps(nonAggression: 1));
        Dictionary<SeatId, int> open = new() { [A] = AgreementLimits.MaxOpenPerSide - 2 };

        Assert.Equal([0, 1, 2, 3], Choose(requests, oneSlot, open: open, draw: 0));
        Assert.Equal([0, 1, 2, 4], Choose(requests, oneSlot, open: open, draw: 0.99));
    }

    /// <summary>The choice always draws once.</summary>
    /// <remarks>
    /// <para>Purpose: New: the reference draws once even when no entry is left out, and a port that skips the draw would shift every later draw.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One draw for no requests, for requests that all fit, and for requests that do not.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheChoiceDrawsOnceWhateverTheNumberOfRequests()
    {
        foreach (NewAgreementRequest[] requests in new[] { [], new[] { Request(0, AgreementKind.NonAggression, A) }, [Request(0, AgreementKind.NonAggression, A), Request(1, AgreementKind.NonAggression, B)] })
        {
            int draws = 0;
            NewAgreementChoice.Choose(requests, new Dictionary<AgreementKind, IReadOnlySet<SeatId>>(), new Dictionary<SeatId, int>(), Limits(Caps(nonAggression: 1)), () => ++draws * 0);

            Assert.Equal(1, draws);
        }
    }

}
