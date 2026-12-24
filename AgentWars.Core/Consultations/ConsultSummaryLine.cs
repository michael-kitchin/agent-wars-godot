using System.Globalization;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Consultations;

/// <summary>Writes the activity-log lines that end a consultation.</summary>
/// <remarks>
/// <para>Purpose: The reference's log says how long planning took and what it ordered, or why it gave no orders. The lines hold counts and fixed sentences, never a prompt, a reply or a message.</para>
/// <para>When to use: By <see cref="Consultation"/> when a consultation ends.</para>
/// <para>Expected outcome: The same wording as the reference's, with its counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ConsultSummaryLine
{
    /// <summary>The line of a plan that was applied.</summary>
    /// <remarks>
    /// <para>Purpose: "AI planning complete in {ms} ms: …" with the counts of the orders.</para>
    /// <para>When to use: When a consultation finished.</para>
    /// <para>Expected outcome: Movement and ranged counts, then air strikes, ferry and missile launches, or for a battle's beat air strikes, ferry and embarks as the reference writes them, and the held, converted and validation notes when there are any, and the tokens used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outcome">What the reply applied.</param>
    /// <param name="elapsed">How long planning took.</param>
    /// <param name="usage">The tokens that the consultation used.</param>
    public static string Planned(ReplyOutcome outcome, TimeSpan elapsed, ConsultUsage usage)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(usage);
        OrderSet orders = outcome.Orders;
        string held = outcome.HeldReasons.Length > 0 ? $"; held {outcome.HeldReasons.Length}" : string.Empty;
        string march = outcome.ConvertedToMarch.Length > 0 ? $"; converted to march {outcome.ConvertedToMarch.Length}" : string.Empty;
        string dropped = outcome.DropReasons.Length > 0 ? $"; {outcome.DropReasons.Length} validation note(s)" : string.Empty;
        string tokens = usage.InputTokens > 0 || usage.OutputTokens > 0 ? $"; session tokens in/out {usage.InputTokens}/{usage.OutputTokens}" : string.Empty;
        // A battle reply keeps its rows in BattleOrders, and the reference counts its embarks where a turn counts missiles.
        string counts = outcome.BattleOrders is { } beat
            ? string.Create(CultureInfo.InvariantCulture, $"{beat.Moves.Length} movement, {beat.Ranged.Length} ranged, {beat.Strikes.Length} air strike(s), {beat.Ferries.Length} ferry, {beat.Embarks.Length} embark")
            : string.Create(CultureInfo.InvariantCulture, $"{orders.Moves.Length} movement, {orders.RangedAttacks.Length} ranged, {orders.AirStrikes.Length} air strike(s), {orders.Ferries.Length} ferry, {orders.MissileLaunches.Length} missile launch(es)");
        return string.Create(CultureInfo.InvariantCulture, $"AI planning complete in {(long)elapsed.TotalMilliseconds} ms: {counts}{held}{march}{dropped}{tokens}.");
    }
}
