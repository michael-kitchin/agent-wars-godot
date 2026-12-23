using System.Globalization;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Messages;

/// <summary>The sentences that say why a tab has no words.</summary>
/// <remarks>
/// <para>Purpose: Ports `resolveCommanderTabAbsence` and `formatCommanderAbsenceMessage` of the reference.</para>
/// <para>When to use: By <see cref="MessageWindowModel"/> when it opens or changes.</para>
/// <para>Expected outcome: Static functions with no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AbsenceText
{
    /// <summary>Finds the reason a commander has no words.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat, a missing model and a time-out come first, as in the reference. A commander that was consulted and said nothing, one that is planning, one that is ready and the built-in commander have no reason, so their tabs stay off.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: A reason, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standing">What the host says about the commander.</param>
    /// <param name="consultedWithoutProse">Whether the last consult ended without words.</param>
    /// <returns>The reason, or null.</returns>
    public static AbsenceReason? Resolve(SeatStanding standing, bool consultedWithoutProse)
    {
        ArgumentNullException.ThrowIfNull(standing);
        if (standing.Phase == CommanderPhase.Out || standing.OutTurn is not null)
        {
            return AbsenceReason.KnockedOut;
        }

        if (standing.NoModel)
        {
            return AbsenceReason.NoModel;
        }

        if (standing.Phase == CommanderPhase.TimedOut)
        {
            return AbsenceReason.TimedOut;
        }

        if (consultedWithoutProse || standing.Phase == CommanderPhase.Planning)
        {
            return null;
        }

        if (standing.NotInBattle)
        {
            return AbsenceReason.NotInBattle;
        }

        if (standing.NoUnitsInBattle)
        {
            return AbsenceReason.NoUnitsInBattle;
        }

        if (standing.ConsultFailed)
        {
            return AbsenceReason.ConsultFailed;
        }

        return standing.Phase == CommanderPhase.StandingOrders ? AbsenceReason.NoNewConsult : null;
    }

    /// <summary>Writes the sentence for a reason.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording, with the turn when it is known and positive.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    /// <param name="turn">The turn the reason belongs to, or null.</param>
    /// <returns>The sentence.</returns>
    public static string Format(AbsenceReason reason, int? turn)
    {
        string? at = turn is > 0 ? turn.Value.ToString(CultureInfo.InvariantCulture) : null;
        return reason switch
        {
            AbsenceReason.KnockedOut => at is null ? "Knocked out." : $"Knocked out on turn {at}.",
            AbsenceReason.NoModel => "No commander model is set.",
            AbsenceReason.TimedOut => at is null ? "No reply in time, so its standing orders ran instead." : $"No reply in time on turn {at}, so its standing orders ran instead.",
            AbsenceReason.NoNewConsult => "No new consult was required, so its standing orders still apply.",
            AbsenceReason.NotInBattle => "Not in this battle.",
            AbsenceReason.NoUnitsInBattle => "No units left in this battle.",
            AbsenceReason.ConsultFailed => "The consult failed.",
            _ => throw new ArgumentOutOfRangeException(nameof(reason)),
        };
    }

    /// <summary>Finds and writes the line for a commander with no words.</summary>
    /// <remarks>
    /// <para>Purpose: One call for the window.</para>
    /// <para>When to use: When the window opens or changes.</para>
    /// <para>Expected outcome: The sentence, or null when the tab stays as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standing">What the host says about the commander.</param>
    /// <param name="consultedWithoutProse">Whether the last consult ended without words.</param>
    /// <returns>The sentence, or null.</returns>
    public static string? Line(SeatStanding standing, bool consultedWithoutProse)
    {
        ArgumentNullException.ThrowIfNull(standing);
        AbsenceReason? reason = Resolve(standing, consultedWithoutProse);
        if (reason is not { } found)
        {
            return null;
        }

        int? turn = found switch
        {
            AbsenceReason.KnockedOut => standing.OutTurn,
            AbsenceReason.TimedOut => standing.TimedOutTurn,
            _ => null,
        };
        return Format(found, turn);
    }
}
