using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Battles.Reports;

/// <summary>The end summary of a battle that the player fought.</summary>
/// <remarks>
/// <para>Purpose: A short account that the reference does not have: the beats fought and each side's sub-units lost and destroyed. It is counted on the client and never recorded.</para>
/// <para>When to use: When a battle that the player fought ends.</para>
/// <para>Expected outcome: A title and lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title.</param>
/// <param name="Lines">The lines.</param>
public sealed record BattleSummaryText(string Title, ImmutableArray<string> Lines)
{
    /// <summary>Joins the lines with line feeds.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog shows the lines in one label.</para>
    /// <para>When to use: When drawing the summary.</para>
    /// <para>Expected outcome: The lines apart from the title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Body => string.Join('\n', Lines);
}

/// <summary>Builds the end summary of a battle.</summary>
/// <remarks>
/// <para>Purpose: Says only what the client knows. When it missed beats, the losses read "since beat {n}", and with no playback seen they are left out.</para>
/// <para>When to use: When a battle that the player fought ends.</para>
/// <para>Expected outcome: A <see cref="BattleSummaryText"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleSummary
{
    /// <summary>The title of every summary.</summary>
    /// <remarks>
    /// <para>Purpose: One heading.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Title = "Battle summary";

    /// <summary>Builds the summary.</summary>
    /// <remarks>
    /// <para>Purpose: Lines for "You" first, then every other side that took part.</para>
    /// <para>When to use: When the battle has ended.</para>
    /// <para>Expected outcome: The summary.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="tally">What was counted.</param>
    /// <param name="player">The player's owner.</param>
    /// <param name="sideName">Names the side of an owner.</param>
    public static BattleSummaryText Build(BattleTally tally, Owner player, Func<Owner, string> sideName)
    {
        ArgumentNullException.ThrowIfNull(tally);
        ArgumentNullException.ThrowIfNull(sideName);
        int beats = Math.Max(tally.LastPlayed, 0);
        if (tally.LastPlayed == 0 && tally.LastSeen <= 1)
        {
            return new BattleSummaryText(Title, ["No beats fought."]);
        }

        int fought = tally.LastPlayed > 0 ? beats : Math.Max(tally.LastSeen - 1, 0);
        List<string> lines = [string.Create(CultureInfo.InvariantCulture, $"Beats fought: {fought}")];
        string title = Title;
        if (tally.LastPlayed > 0)
        {
            if (tally.Incomplete)
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"Losses since beat {tally.FirstSeen}:"));
            }

            IEnumerable<Owner> owners = tally.Lost.Keys.Concat(tally.Destroyed.Keys).Append(player).Distinct()
                .OrderBy(owner => owner == player ? 0 : owner == Owner.Neutral ? 2 : 1).ThenBy(owner => owner.ToString(), StringComparer.Ordinal);
            foreach (Owner owner in owners)
            {
                int lost = tally.Lost.GetValueOrDefault(owner, []).Count;
                int destroyed = tally.Destroyed.GetValueOrDefault(owner, []).Count;
                string name = owner == player ? "You" : sideName(owner);
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"{name}: {Count(lost)} lost, {destroyed} destroyed"));
            }
        }

        return new BattleSummaryText(title, [.. lines]);
    }

    /// <summary>Counts sub-units with the right noun.</summary>
    /// <param name="count">The number.</param>
    private static string Count(int count) => string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? "sub-unit" : "sub-units")}");
}
