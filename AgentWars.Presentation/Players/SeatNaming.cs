namespace AgentWars.Presentation.Players;

/// <summary>The one name that every place uses for a seat.</summary>
/// <remarks>
/// <para>Purpose: The top bar, the chat and the battle banner call a seat by its side's name, which a loaded match keeps from its file. The Players tab and the drop sentences used the name the person signed in with, so one person had two names. This class gives the side's name first, and the person's own name beside it when it differs.</para>
/// <para>When to use: By the Players tab feed, the drop dialog and the banners.</para>
/// <para>Expected outcome: Pure functions of the feed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatNaming
{
    /// <summary>Makes the side's name of a seat, as the top bar shows it.</summary>
    /// <remarks>
    /// <para>Purpose: One name for a seat.</para>
    /// <para>When to use: By every sentence and row that names a seat.</para>
    /// <para>Expected outcome: The seat's name from the view, else the person's own name, else the nickname, else the side's own name, else "Seat N".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feed">The feed.</param>
    /// <param name="seat">The seat's number.</param>
    public static string SideOf(PlayersFeed feed, int seat)
    {
        ArgumentNullException.ThrowIfNull(feed);
        PlayersFeedSeat? row = feed.Seats.FirstOrDefault(candidate => candidate.Seat == seat);
        string? own = feed.Humans.FirstOrDefault(human => human.Seat == seat)?.Name;
        foreach (string? candidate in new[] { row?.Name, own, row?.Nickname, row?.SideName })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return $"Seat {seat}";
    }

    /// <summary>Finds who plays a seat when that differs from the side's name.</summary>
    /// <remarks>
    /// <para>Purpose: A person who signed in as "Halyard" and sits at the seat that the file calls "Player 2" is told apart from it.</para>
    /// <para>When to use: By the rows and the drop sentences.</para>
    /// <para>Expected outcome: The person's name, or null when it is the side's name, is not known, or the feed has not got the side's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feed">The feed.</param>
    /// <param name="seat">The seat's number.</param>
    public static string? PlayedBy(PlayersFeed feed, int seat)
    {
        ArgumentNullException.ThrowIfNull(feed);
        string? side = feed.Seats.FirstOrDefault(candidate => candidate.Seat == seat)?.Name;
        string? own = feed.Humans.FirstOrDefault(human => human.Seat == seat)?.Name;
        return string.IsNullOrWhiteSpace(side) || string.IsNullOrWhiteSpace(own) || string.Equals(side, own, StringComparison.Ordinal) ? null : own;
    }

    /// <summary>Makes the name for a sentence, such as "Halyard (Player 2)".</summary>
    /// <remarks>
    /// <para>Purpose: A sentence says who the person is and which side they play.</para>
    /// <para>When to use: By the drop dialog and the banners.</para>
    /// <para>Expected outcome: The person's name with the side's name in brackets when they differ, else the side's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feed">The feed.</param>
    /// <param name="seat">The seat's number.</param>
    public static string Sentence(PlayersFeed feed, int seat) =>
        PlayedBy(feed, seat) is { } person ? $"{person} ({SideOf(feed, seat)})" : SideOf(feed, seat);
}
