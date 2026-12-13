using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Production;

/// <summary>The reasons a build queue pauses, and the words that tell them.</summary>
/// <remarks>
/// <para>Purpose: A commander's tool names the reasons in words, in the reference's order.</para>
/// <para>When to use: Called by the production tool, and later by the briefing.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class QueuePauseText
{
    /// <summary>Tells the reasons that pause a queue.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's list: occupation, then all cells fortified, then the unit cap.</para>
    /// <para>When to use: Called when a tool lists a hex's queue.</para>
    /// <para>Expected outcome: The reasons in order, and none when no item is next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="buildable">Whether the seat may produce on the hex</param>
    /// <param name="next">The next item to build, or null</param>
    /// <param name="fortifiableLeft">The cells that can still be fortified</param>
    /// <param name="maxed">The unit types at their cap</param>
    public static ImmutableArray<QueuePauseReason> Reasons(bool buildable, QueueItem? next, int fortifiableLeft, IReadOnlySet<QueueItem> maxed)
    {
        ArgumentNullException.ThrowIfNull(maxed);
        GameLog.Trace("Listing the pause reasons of a queue");
        if (next is not { } item)
        {
            return [];
        }

        ImmutableArray<QueuePauseReason>.Builder reasons = ImmutableArray.CreateBuilder<QueuePauseReason>();
        if (!buildable)
        {
            reasons.Add(QueuePauseReason.Occupation);
        }

        if (item == QueueItem.Fortification && fortifiableLeft <= 0)
        {
            reasons.Add(QueuePauseReason.AllCellsFortified);
        }

        if (BuildRules.UnitTypeOf(item) is not null && maxed.Contains(item))
        {
            reasons.Add(QueuePauseReason.UnitCap);
        }

        return reasons.ToImmutable();
    }

    /// <summary>Writes a reason in words.</summary>
    /// <remarks>
    /// <para>Purpose: The tool shows these words to the model.</para>
    /// <para>When to use: Called by the production tool.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: An argument out of range exception for a reason it does not know.</para>
    /// </remarks>
    /// <param name="reason">The reason</param>
    public static string Of(QueuePauseReason reason) => reason switch
    {
        QueuePauseReason.Occupation => "occupying units or fortifications required",
        QueuePauseReason.AllCellsFortified => "every city cell fortified",
        QueuePauseReason.UnitCap => "unit cap reached",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a pause reason."),
    };
}
