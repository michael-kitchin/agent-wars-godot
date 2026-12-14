using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the pure rules of one agreement.</summary>
/// <remarks>
/// <para>Purpose: Checks the pure rules of one agreement.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreements.test.ts</c>, with the fixed close reasons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementRulesTests
{
    /// <summary>Each word of an agreement parses back to its value.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the guards case of <c>sideAgreements.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The statuses, intents and decisions round trip, and other words, empty text and null are refused.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryTextParsesBackToItsValueAndOthersParseToNothing()
    {
        foreach (AgreementStatus status in Enum.GetValues<AgreementStatus>())
        {
            Assert.Equal(status, AgreementNames.TryParseStatus(AgreementNames.Of(status)));
        }

        foreach (AgreementIntent intent in Enum.GetValues<AgreementIntent>())
        {
            Assert.Equal(intent, AgreementNames.TryParseIntent(AgreementNames.Of(intent)));
        }

        foreach (AgreementDecision decision in Enum.GetValues<AgreementDecision>())
        {
            Assert.Equal(decision, AgreementNames.TryParseDecision(AgreementNames.Of(decision)));
        }

        foreach (string? other in new string?[] { "allied", string.Empty, null })
        {
            Assert.Null(AgreementNames.TryParseStatus(other));
            Assert.Null(AgreementNames.TryParseIntent(other));
            Assert.Null(AgreementNames.TryParseDecision(other));
            Assert.Null(AgreementNames.TryParseKind(other));
        }
    }

    /// <summary>Every kind and intent has a label.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the labels case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No label is empty, and the frozen texts are as in the reference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryKindAndIntentHasAReadableLabel()
    {
        foreach (AgreementKind kind in AgreementNames.Kinds)
        {
            Assert.NotEmpty(AgreementNames.Label(kind));
        }

        Assert.Equal(["keep", "opportunistic", "plan to break"], Enum.GetValues<AgreementIntent>().Select(AgreementNames.Label));
        Assert.Equal("No-entry zone", AgreementNames.Label(AgreementKind.NoEntryZone));
    }

    /// <summary>The end turn is capped at ten turns from the start and never in the past.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the end-turn case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A turn in range stays, a long one is cut to the tenth turn, and a past, fractional or missing one gives null.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheEndTurnIsCappedAtTenTurnsAndNeverInThePast()
    {
        Assert.Equal(8, AgreementRules.ResolveEndTurn(5, 5, 8));
        Assert.Equal(14, AgreementRules.ResolveEndTurn(5, 5, 20));
        Assert.Null(AgreementRules.ResolveEndTurn(5, 5, 4));
        Assert.Null(AgreementRules.ResolveEndTurn(5, 5, null));
        Assert.Null(AgreementRules.ResolveEndTurn(5, 5, 8.5));
        Assert.Null(AgreementRules.ResolveEndTurn(5, 15, 15));
        Assert.Null(AgreementRules.ResolveEndTurn(5, 5, double.NaN));
    }

    /// <summary>Standing follows the stored status, the other side and the end turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the standing case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Closed statuses stay, an open one lapses when the other side is out, expires after its end turn, and otherwise keeps its status.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void StandingFollowsTheStatusTheOtherSideAndTheEndTurn()
    {
        static AgreementStanding At(AgreementStatus status, int endTurn, bool active) => AgreementRules.Standing(status, endTurn, 10, active);

        foreach ((AgreementStatus status, AgreementStanding standing) in new[] { (AgreementStatus.Ended, AgreementStanding.Ended), (AgreementStatus.BrokenByThem, AgreementStanding.BrokenByThem), (AgreementStatus.BrokenByMe, AgreementStanding.BrokenByMe) })
        {
            Assert.Equal(standing, At(status, 5, false));
            Assert.Equal(standing, At(status, 20, true));
        }

        Assert.Equal(AgreementStanding.Lapsed, At(AgreementStatus.Active, 20, false));
        Assert.Equal(AgreementStanding.Lapsed, At(AgreementStatus.Proposed, 5, false));
        Assert.Equal(AgreementStanding.Expired, At(AgreementStatus.Proposed, 5, true));
        Assert.Equal(AgreementStanding.Active, At(AgreementStatus.Active, 10, true));
        Assert.Equal(AgreementStanding.Proposed, At(AgreementStatus.Proposed, 12, true));
    }

    /// <summary>Only proposed and active standings are open.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the open case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The open standings are exactly two.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnlyProposedAndActiveStandingsAreOpen()
    {
        Assert.Equal([AgreementStanding.Proposed, AgreementStanding.Active], Enum.GetValues<AgreementStanding>().Where(AgreementRules.IsOpen));
    }

    /// <summary>The game closes an agreement with a fixed reason and recognises it again.</summary>
    /// <remarks>
    /// <para>Purpose: New: the reasons are exact texts in the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each cause has its own text, the reading maps it back, and other text maps to nothing.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheGameClosesAnAgreementWithAFixedReasonThatItRecognisesAgain()
    {
        Assert.Equal("Ended by the game: the match no longer allows this agreement.", AgreementGameClose.Reason(AgreementCloseCause.NotAllowed));
        Assert.Equal("Ended by the game: a newer agreement with this side replaced it.", AgreementGameClose.Reason(AgreementCloseCause.Replaced));
        foreach (AgreementCloseCause cause in Enum.GetValues<AgreementCloseCause>())
        {
            Assert.Equal(cause, AgreementRules.GameCloseCause(AgreementGameClose.Reason(cause)));
        }

        Assert.Null(AgreementRules.GameCloseCause("We agreed to stop."));
    }

}
