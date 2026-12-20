using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Board;

/// <summary>Names the sides of a match for the screen.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>sideDisplayName</c>, so a side reads the same in every panel.</para>
/// <para>When to use: Wherever a seat or an owner is named, such as the top bar, the stack callout and the dialogs.</para>
/// <para>Expected outcome: A nickname when the seat has one, else Human for a human seat, else the short name of the home region, else the seat's ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideNames
{
    /// <summary>The name of the neutral owner.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral units and ground need one label.</para>
    /// <para>When to use: By <see cref="Of(GameMap, MatchView, Owner)"/>.</para>
    /// <para>Expected outcome: Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeutralName = "Neutral";

    /// <summary>The name that a human seat shows when it has no nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's default human nickname.</para>
    /// <para>When to use: By <see cref="Of(GameMap, SeatSummary)"/>.</para>
    /// <para>Expected outcome: Human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HumanName = "Human";

    /// <summary>Names one seat of a match state.</summary>
    /// <remarks>
    /// <para>Purpose: A state built from a view holds seats, not summaries, and the tooltips name them.</para>
    /// <para>When to use: By text that reads a <see cref="MatchState"/>.</para>
    /// <para>Expected outcome: The same name as for the seat's summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="seat">The seat to name.</param>
    public static string Of(GameMap map, MatchSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        return Of(map, new SeatSummary(seat.Id, seat.Kind, seat.Code, seat.Home.Id, seat.Nickname, null, null));
    }

    /// <summary>Names one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's order of nickname, human default, home short name and seat ID.</para>
    /// <para>When to use: For each seat summary of a view.</para>
    /// <para>Expected outcome: A non-empty name without the control characters that the chat keys use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="seat">The seat to name.</param>
    public static string Of(GameMap map, SeatSummary seat)
    {
        string nickname = Nicknames.Normalize(seat.Nickname);
        if (nickname.Length > 0)
        {
            return Clean(nickname);
        }

        if (seat.Kind == SeatKind.Human)
        {
            return HumanName;
        }

        HomeRegion? home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, seat.HomeId, StringComparison.Ordinal));
        string homeName = home is null ? string.Empty : ShortSideName.Of(home.DisplayName);
        return Clean(homeName.Trim().Length > 0 ? homeName : seat.Id.ToString());
    }

    /// <summary>Names the home region of one seat, whatever its kind.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat's name is Human or a nickname, and the Players tab also needs where that seat plays.</para>
    /// <para>When to use: When a row shows a seat's home next to its player.</para>
    /// <para>Expected outcome: The short name of the home region, else the seat's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="seat">The seat to name.</param>
    public static string HomeOf(GameMap map, SeatSummary seat)
    {
        HomeRegion? home = map.Homes.FirstOrDefault(candidate => string.Equals(candidate.Id, seat.HomeId, StringComparison.Ordinal));
        string homeName = home is null ? string.Empty : ShortSideName.Of(home.DisplayName);
        return Clean(homeName.Trim().Length > 0 ? homeName : seat.Id.ToString());
    }

    /// <summary>Names an owner as seen in a view.</summary>
    /// <remarks>
    /// <para>Purpose: Units and ground belong to owners, not seat summaries.</para>
    /// <para>When to use: When a row or a caption names who holds a unit or a hex.</para>
    /// <para>Expected outcome: Neutral for the neutral owner, else the seat's name. A seat that the view does not list reads as its seat ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="view">The view that lists the seats.</param>
    /// <param name="owner">The owner to name.</param>
    public static string Of(GameMap map, MatchView view, Owner owner)
    {
        if (owner.Seat is not { } seat)
        {
            return NeutralName;
        }

        SeatSummary? summary = view.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        return summary is null ? seat.ToString() : Of(map, summary);
    }

    /// <summary>Removes the two control characters that the chat keys use as separators.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the reference's <c>withoutChatKeySeparators</c>.</para>
    /// <para>When to use: On every name before it is returned.</para>
    /// <para>Expected outcome: The text without U+0000 and U+0001.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The name to clean.</param>
    private static string Clean(string value) => value.Replace("\0", string.Empty, StringComparison.Ordinal).Replace("\u0001", string.Empty, StringComparison.Ordinal);
}
