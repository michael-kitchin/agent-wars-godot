using AgentWars.Core.Logging;

namespace AgentWars.Core.Diplomacy;

/// <summary>Ends an agreement for the game.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>endSideAgreementByGame</c> and <c>SIDE_AGREEMENT_GAME_CLOSE_REASONS</c>.</para>
/// <para>When to use: When the match stops allowing an agreement, or a newer one replaces it.</para>
/// <para>Expected outcome: The agreement ends on the current turn or earlier, with a fixed reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementGameClose
{
    /// <summary>Returns the fixed reason for a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two texts of the reference.</para>
    /// <para>When to use: When the game ends an agreement or recognises such an end.</para>
    /// <para>Expected outcome: The reason text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">The cause.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a cause.</exception>
    public static string Reason(AgreementCloseCause cause) => cause switch
    {
        AgreementCloseCause.NotAllowed => "Ended by the game: the match no longer allows this agreement.",
        AgreementCloseCause.Replaced => "Ended by the game: a newer agreement with this side replaced it.",
        _ => throw new ArgumentOutOfRangeException(nameof(cause), cause, "Not a close cause."),
    };

    /// <summary>Ends one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>endSideAgreementByGame</c>: the status becomes ended, the last turn is the earlier of its own and the current turn, and the reason is the fixed text.</para>
    /// <para>When to use: When the game closes an agreement.</para>
    /// <para>Expected outcome: The new state and true, or the same state and false when the agreement already stood so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state.</param>
    /// <param name="agreement">The agreement.</param>
    /// <param name="turnNumber">The current turn.</param>
    /// <param name="cause">The cause.</param>
    public static (MatchDiplomacy Diplomacy, bool Changed) End(MatchDiplomacy diplomacy, SideAgreement agreement, int turnNumber, AgreementCloseCause cause)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(agreement);
        GameLog.Debug("The game ends agreement {0} on turn {1}", agreement.Id, turnNumber);
        var update = new AgreementUpdate
        {
            Id = agreement.Id,
            Terms = agreement.Terms,
            Zone = agreement.Zone,
            EndTurn = Math.Min(agreement.EndTurn, turnNumber),
            Status = AgreementStatus.Ended,
            Intent = agreement.Intent,
            Reason = Reason(cause),
            TurnNumber = turnNumber,
        };
        AgreementUpdateResult? result = AgreementRecords.Update(diplomacy, update);
        return result is { Changed: true } ? (result.Diplomacy, true) : (diplomacy, false);
    }
}
