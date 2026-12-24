using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>One row of the Players tab, worded.</summary>
/// <remarks>
/// <para>Purpose: The name, detail line, badges and actions of one seat.</para>
/// <para>When to use: Built by <see cref="PlayersTabModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. The seat number picks the flag drawn beside the name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlayersRowView
{
    /// <summary>The seat's number.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the row's flag and ties the row's buttons to the seat.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> names the card, shows the seat's flag and sends the seat with each button.</para>
    /// <para>Expected outcome: The seat's number, from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Seat { get; init; }

    /// <summary>The name shown at the top of the row.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player who holds the seat.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> shows it, cut with an ellipsis when it is too long.</para>
    /// <para>Expected outcome: "You" for this client's seat, "Open seat" for a human seat with no player, "AI commander" for an AI with no name, or the seat's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The line under the name.</summary>
    /// <remarks>
    /// <para>Purpose: Says who plays the seat, its home and, for a commander, what it has cost.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> shows it in small muted text.</para>
    /// <para>Expected outcome: Human, Played by a name, a stand-in or the commander's model, then the home, the cost, the consultations and the last consult when they apply; never empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Detail { get; init; }

    /// <summary>The text at the right of the row, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat's state at a glance.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> shows it, in error color when <see cref="Highlight"/> is true.</para>
    /// <para>Expected outcome: "Knocked out", "Open", "Away" with how long, or a person's round trip in milliseconds; null shows nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Right { get; init; }

    /// <summary>Small marks shown beside the name, such as Host, AI and Stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the host player's seat and who leads the seat.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> draws each one and counts human rows as those without the AI badge.</para>
    /// <para>Expected outcome: Host first when it applies, then Stand-in or AI; empty for a plain human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> Badges { get; init; }

    /// <summary>The seat controls that the row offers.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the player in control the wait switch and the release, hand-to-AI and remove buttons where they apply.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> adds a control for each flag that is true.</para>
    /// <para>Expected outcome: Every flag false for a client that is not in control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RowActions Actions { get; init; }

    /// <summary>Whether the row is outlined, which it is while the match waits for the seat or its player is away.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the eye to the seats that hold up the match.</para>
    /// <para>When to use: <see cref="PlayersTabModel.Of"/> sets it; <c>PlayersTab</c> colors the card's border and the right text from it.</para>
    /// <para>Expected outcome: True when the seat is waited for or its human player is away; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Highlight { get; init; }

    /// <summary>The name of the seat's home, or null when the seat has none.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side in the question that Give to AI asks.</para>
    /// <para>When to use: Read by <see cref="HandToAiText"/>.</para>
    /// <para>Expected outcome: The home region's display name of a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? HomeName { get; init; }
}
