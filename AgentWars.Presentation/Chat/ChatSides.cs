using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Chat;

/// <summary>One side of the match with its name.</summary>
/// <remarks>
/// <para>Purpose: The panel names sides by the same names as the top bar.</para>
/// <para>When to use: In <see cref="ChatSides.Seats"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Name">The name shown for it.</param>
public sealed record ChatSide(SeatId Seat, string Name);

/// <summary>Who is in the match and whom the viewer may write to.</summary>
/// <remarks>
/// <para>Purpose: Gathers what the chat panel needs from a view, so the model never reads a whole view.</para>
/// <para>When to use: Built with <see cref="From"/> for each view that is shown.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Viewer">The seat of this client, or null for an observer.</param>
/// <param name="Seats">Every seat of the match with its name, in seat order.</param>
/// <param name="CanWritePublic">Whether the viewer may write to Public.</param>
/// <param name="Recipients">The seats the viewer may write to now, in seat order.</param>
public sealed record ChatSides(SeatId? Viewer, ImmutableArray<ChatSide> Seats, bool CanWritePublic, ImmutableArray<SeatId> Recipients)
{
    /// <summary>The table that turns side codes in a text into names.</summary>
    /// <remarks>
    /// <para>Purpose: Texts name sides by their codes, such as a1.</para>
    /// <para>When to use: By <see cref="ChatPanelState.History"/>.</para>
    /// <para>Expected outcome: Empty unless the sides come from <see cref="From"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, string> Codes { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>The sides of a match as the viewer knows them.</summary>
    /// <remarks>
    /// <para>Purpose: Names every seat with <see cref="SideNames"/> and copies the view's diplomacy.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: The sides.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or view.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="view">The view that is shown.</param>
    /// <param name="viewer">The seat of this client, or null when observing.</param>
    public static ChatSides From(GameMap map, MatchView view, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<ChatSide> seats = [.. view.Seats.Select(seat => new ChatSide(seat.Id, SideNames.Of(map, seat)))];
        return new ChatSides(viewer, seats, view.Diplomacy.CanWritePublic, view.Diplomacy.Recipients.IsDefault ? [] : view.Diplomacy.Recipients)
        {
            Codes = SideCodeText.Names([.. view.Seats.Select(seat => (seat.Code, SideNames.Of(map, seat)))]),
        };
    }

    /// <summary>Whether the viewer can send anything at all.</summary>
    /// <remarks>
    /// <para>Purpose: An observer, a player who is out of everyone's reach and a player with nobody to write to see no field.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: True for a seat that may write to Public or to at least one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanSend => Viewer is not null && (CanWritePublic || !Recipients.IsDefaultOrEmpty);

    /// <summary>Names a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A line can name a seat that the view does not list.</para>
    /// <para>When to use: By the history and the staged rows.</para>
    /// <para>Expected outcome: The seat's name, or "Side N".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public string NameOf(SeatId seat)
    {
        foreach (ChatSide side in Seats)
        {
            if (side.Seat == seat)
            {
                return side.Name;
            }
        }

        return "Side " + seat.Number;
    }
}
