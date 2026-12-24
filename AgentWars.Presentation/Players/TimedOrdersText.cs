using System.Globalization;
using AgentWars.Core.Text;

namespace AgentWars.Presentation.Players;

/// <summary>Words what happened to a player's drafts when a clock ran out.</summary>
/// <remarks>
/// <para>Purpose: The host commits the legal drafts and drops the rest, and the player must be told which, in one toast.</para>
/// <para>When to use: When the host says that orders were dropped.</para>
/// <para>Expected outcome: One sentence, naming at most three of the host's reasons and counting the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TimedOrdersText
{
    /// <summary>The most reasons that the toast names.</summary>
    public const int Named = 3;

    /// <summary>Words the dropped orders.</summary>
    /// <remarks>
    /// <para>Purpose: A toast that says what time did to the drafts.</para>
    /// <para>When to use: When <c>ordersDropped</c> arrives.</para>
    /// <para>Expected outcome: For example "Time ran out. The host dropped 2 orders: no route; out of range."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">Whether the orders were for a turn or a beat.</param>
    /// <param name="problems">The host's reasons, one for each dropped order.</param>
    public static string Dropped(ClockKindInput kind, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        string what = kind == ClockKindInput.Beat ? "beat" : "turn";
        string[] clean = [.. problems.Where(text => !string.IsNullOrWhiteSpace(text)).Select(text => text.Trim().TrimEnd('.'))];
        int count = Math.Max(problems.Count, 1);
        string head = string.Create(CultureInfo.InvariantCulture, $"Time ran out. The host dropped {count} {Counted.Word(count, "order", "orders")} from the {what}");
        if (clean.Length == 0)
        {
            return head + ".";
        }

        string named = string.Join("; ", clean.Take(Named));
        int more = clean.Length - Named;
        return head + ": " + named + (more > 0 ? string.Create(CultureInfo.InvariantCulture, $"; and {more} more.") : ".");
    }
}
