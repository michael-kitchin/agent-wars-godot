using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks what the options allow, and the rows of limits a commander reads.</summary>
/// <remarks>
/// <para>Purpose: Checks what the options allow, and the rows of limits a commander reads.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementAvailability.test.ts</c> and <c>sideAgreementLimitRows.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementAvailabilityTests
{
    /// <summary>The second seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId B = new(2);

    /// <summary>The third seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId C = new(3);

    /// <summary>Makes a match of four seats that are all AI or human.</summary>
    /// <remarks>
    /// <para>Purpose: The limits cases need three other sides.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: A match with four seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Four() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);

    /// <summary>With default choices every kind is open to all but one of the three other sides, one per side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementAvailability.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three opponents, a cap of 2 for each kind, and five one-per-side kinds.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithDefaultChoicesEveryKindIsOpenToAllButOneOfTheThreeOtherSidesOnePerSide()
    {
        AgreementAvailability availability = AgreementAvailability.Read(Four());

        Assert.Equal(3, availability.OpponentCount);
        Assert.Equal(AgreementNames.Kinds.Select(_ => 2), AgreementNames.Kinds.Select(availability.Caps.For));
        Assert.Equal(5, availability.OnePerSideKinds.Count);
    }

    /// <summary>The caps, the one-per-side kinds and the available kinds follow the stored choices.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Non-aggression has a cap of 1 and is one per side, and the no-entry zone is off and not offered.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCapsTheOnePerSideKindsAndTheAvailableKindsFollowTheStoredChoices()
    {
        MatchState state = DiplomacyMatches.With(Four(), new DiplomacySettings { Agreements = AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive, NoEntryZone = AgreementAllowance.Off } });

        AgreementAvailability availability = AgreementAvailability.Read(state);

        Assert.Equal([1, 0], [availability.Caps.NonAggression, availability.Caps.NoEntryZone]);
        Assert.Equal([AgreementKind.NonAggression], availability.OnePerSideKinds);
        Assert.DoesNotContain(AgreementKind.NoEntryZone, availability.Kinds);
        Assert.Equal(availability.Caps, availability.Limits.Caps);
    }

    /// <summary>A match with no seats offers nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the availability test as far as a match without seats can exist here: the reference answers null, and this port answers no sides and no kinds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No opponents and no kinds.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMatchWithNoSeatsOffersNothing()
    {
        AgreementAvailability availability = AgreementAvailability.Read(Four() with { Seats = [] });

        Assert.Equal(0, availability.OpponentCount);
        Assert.Empty(availability.Kinds);
    }

    /// <summary>Default choices give one unused row for each kind, each one per side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementLimitRows.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Five rows with a cap of 2, no partners, 2 free and one per side.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void DefaultChoicesGiveOneUnusedRowPerKindEachOnePerSide()
    {
        ImmutableArray<AgreementLimitRow> rows = AgreementLimitRows.Read(Four(), B, 1)!.Value;

        Assert.Equal(5, rows.Length);
        foreach (AgreementLimitRow row in rows)
        {
            Assert.Equal([2, 0, 2, 1], [row.Cap, row.Partners.Length, row.FreeCount, row.OnePerSide ? 1 : 0]);
        }
    }

    /// <summary>An exclusive kind shows its partner, and a kind that is off has no row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The pact has a cap of 1, the partner and no free place. The zone has no row. An expired agreement shows no partner.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnExclusiveKindShowsItsPartnerAndAKindThatIsOffHasNoRow()
    {
        MatchState state = DiplomacyMatches.With(Four(), new DiplomacySettings { Agreements = AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive, NoEntryZone = AgreementAllowance.Off } });
        state = state with { Diplomacy = AgreementRecords.Insert(state.Diplomacy, new SideAgreement(0, B, C, AgreementKind.NonAggression, 1, 5) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep }).Diplomacy };

        ImmutableArray<AgreementLimitRow> rows = AgreementLimitRows.Read(state, B, 2)!.Value;

        AgreementLimitRow pact = rows.First(row => row.Kind == AgreementKind.NonAggression);
        Assert.Equal([1, 1, 0, 1], [pact.Cap, pact.Partners.Length, pact.FreeCount, pact.OnePerSide ? 1 : 0]);
        Assert.Equal([C], pact.Partners);
        Assert.DoesNotContain(rows, row => row.Kind == AgreementKind.NoEntryZone);
        Assert.Empty(AgreementLimitRows.Read(state, B, 9)!.Value.First(row => row.Kind == AgreementKind.NonAggression).Partners);
    }

    /// <summary>A match with no seats has no rows to show.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMatchWithNoSeatsHasNoRowsToShow()
    {
        Assert.Null(AgreementLimitRows.Read(Four() with { Seats = [] }, B, 1));
    }

}
