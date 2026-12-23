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
    /// <para>Purpose: Supplies the seat's number.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Seat { get; init; }

    /// <summary>The name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The line under the name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line under the name.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Detail { get; init; }

    /// <summary>The text at the right, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the text at the right, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Right { get; init; }

    /// <summary>Small marks such as Host, AI and Stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies small marks such as Host, AI and Stand-in.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> Badges { get; init; }

    /// <summary>The buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the buttons.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RowActions Actions { get; init; }

    /// <summary>Whether the row is outlined, which it is while the match waits for it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the row is outlined, which it is while the match waits for it.</para>
    /// <para>When to use: Set it when a <see cref="PlayersRowView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
