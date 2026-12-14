namespace AgentWars.Core.Diplomacy;

/// <summary>The pure rules for one agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>resolveSideAgreementEndTurn</c>, <c>sideAgreementStanding</c> and <c>isOpenSideAgreementStanding</c>.</para>
/// <para>When to use: When an end turn is read from a reply, or an agreement is shown.</para>
/// <para>Expected outcome: Pure functions, with no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementRules
{
    /// <summary>Resolves the last turn of an agreement from a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveSideAgreementEndTurn</c>: the turn is capped at ten turns from the start and never lies in the past.</para>
    /// <para>When to use: When a reply names an end turn.</para>
    /// <para>Expected outcome: The capped turn, or null when the request is not a whole number or lies before the current turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="startTurn">The first turn.</param>
    /// <param name="currentTurn">The current turn.</param>
    /// <param name="requested">The requested last turn, as a number, or null when the reply gave something else.</param>
    public static int? ResolveEndTurn(int startTurn, int currentTurn, double? requested)
    {
        if (requested is not { } turn || turn != Math.Floor(turn) || double.IsInfinity(turn) || turn < currentTurn)
        {
            return null;
        }

        double capped = Math.Min(turn, (double)startTurn + AgreementLimits.MaxTurns - 1);
        return capped < currentTurn ? null : (int)capped;
    }

    /// <summary>Says how an agreement stands.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementStanding</c>: a closed status stays, an open one lapses when the other side is out and expires after its last turn.</para>
    /// <para>When to use: When an agreement is shown or counted.</para>
    /// <para>Expected outcome: The standing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The stored status.</param>
    /// <param name="endTurn">The last turn.</param>
    /// <param name="currentTurn">The current turn.</param>
    /// <param name="counterpartActive">Whether the other side is still in the match.</param>
    public static AgreementStanding Standing(AgreementStatus status, int endTurn, int currentTurn, bool counterpartActive)
    {
        if (status is not (AgreementStatus.Proposed or AgreementStatus.Active))
        {
            return status switch
            {
                AgreementStatus.Ended => AgreementStanding.Ended,
                AgreementStatus.BrokenByThem => AgreementStanding.BrokenByThem,
                _ => AgreementStanding.BrokenByMe,
            };
        }

        if (!counterpartActive)
        {
            return AgreementStanding.Lapsed;
        }

        if (endTurn < currentTurn)
        {
            return AgreementStanding.Expired;
        }

        return status == AgreementStatus.Proposed ? AgreementStanding.Proposed : AgreementStanding.Active;
    }

    /// <summary>Says whether a standing is open.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isOpenSideAgreementStanding</c>.</para>
    /// <para>When to use: When open agreements are counted or shown with their evidence.</para>
    /// <para>Expected outcome: True only for proposed and active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standing">The standing.</param>
    public static bool IsOpen(AgreementStanding standing) => standing is AgreementStanding.Proposed or AgreementStanding.Active;

    /// <summary>Says why the game closed an agreement, from its reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementGameCloseCause</c>.</para>
    /// <para>When to use: When a closed agreement is shown.</para>
    /// <para>Expected outcome: The cause when the reason is one of the two fixed texts, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The stored reason.</param>
    public static AgreementCloseCause? GameCloseCause(string reason) =>
        string.Equals(reason, AgreementGameClose.Reason(AgreementCloseCause.NotAllowed), StringComparison.Ordinal) ? AgreementCloseCause.NotAllowed
        : string.Equals(reason, AgreementGameClose.Reason(AgreementCloseCause.Replaced), StringComparison.Ordinal) ? AgreementCloseCause.Replaced
        : null;
}
