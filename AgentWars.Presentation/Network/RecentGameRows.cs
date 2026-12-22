using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Network;

namespace AgentWars.Presentation.Network;

/// <summary>Words the list of recent games.</summary>
/// <remarks>
/// <para>Purpose: Turns the remembered hosts into rows with Rejoin (a token is held) or Join.</para>
/// <para>When to use: When the title screen or the join screen shows its recent games.</para>
/// <para>Expected outcome: The newest entry first, at most eight rows, and no secret in any text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecentGameRows
{
    /// <summary>The most rows shown.</summary>
    public const int MaxRows = 8;

    /// <summary>The heading of the list.</summary>
    public const string Heading = "Recent games";

    /// <summary>The note under the list.</summary>
    public const string Note = "The host's machine runs the game and every AI seat. Joining needs no OpenRouter key.";

    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Orders the entries by last use and words each one.</para>
    /// <para>When to use: Each time the list is shown.</para>
    /// <para>Expected outcome: One row for each entry, up to <see cref="MaxRows"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="games">The remembered hosts.</param>
    /// <param name="now">The time to count "ago" from.</param>
    public static ImmutableArray<RecentGameRow> Of(IReadOnlyList<RecentGameInput> games, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(games);
        return
        [
            .. games
                .Select((game, index) => (game, index))
                .OrderByDescending(pair => pair.game.LastUsed)
                .ThenBy(pair => pair.index)
                .Take(MaxRows)
                .Select(pair => RowOf(pair.game, pair.index, now)),
        ];
    }

    /// <summary>Says how long ago a time was.</summary>
    /// <remarks>
    /// <para>Purpose: A short, coarse "ago" for the detail line.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: "just now", "5 min ago", "2 h ago" or "3 days ago".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time since then. A negative one counts as none.</param>
    public static string Ago(TimeSpan elapsed)
    {
        double minutes = Math.Max(0, elapsed.TotalMinutes);
        return minutes switch
        {
            < 1 => "just now",
            < 60 => string.Create(CultureInfo.InvariantCulture, $"{(int)minutes} min ago"),
            < 1440 => string.Create(CultureInfo.InvariantCulture, $"{(int)(minutes / 60)} h ago"),
            _ => string.Create(CultureInfo.InvariantCulture, $"{(int)(minutes / 1440)} days ago"),
        };
    }

    private static RecentGameRow RowOf(RecentGameInput game, int index, DateTimeOffset now)
    {
        string host = game.Host.Contains(':', StringComparison.Ordinal) ? "[" + game.Host + "]" : game.Host;
        string title = game.Port == HostAddress.DefaultPort ? game.Host : string.Create(CultureInfo.InvariantCulture, $"{host}:{game.Port}");
        string detail = $"As {game.Name} · {Ago(now - game.LastUsed)}";
        return game.HasToken
            ? new RecentGameRow(index, title, detail, RecentGameAction.Rejoin, "Rejoin")
            : new RecentGameRow(index, title, detail, RecentGameAction.Join, "Join");
    }
}
