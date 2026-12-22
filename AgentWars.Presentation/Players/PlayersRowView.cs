using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>One row of the Players tab, worded.</summary>
/// <remarks>
/// <para>Purpose: The name, detail line, badges and actions of one seat.</para>
/// <para>When to use: Built by <see cref="PlayersTabModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. The seat number picks the flag drawn beside the name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number.</param>
/// <param name="Name">The name.</param>
/// <param name="Detail">The line under the name.</param>
/// <param name="Right">The text at the right, or null.</param>
/// <param name="Badges">Small marks such as Host, AI and Stand-in.</param>
/// <param name="Actions">The buttons.</param>
/// <param name="Highlight">Whether the row is outlined, which it is while the match waits for it.</param>
public sealed record PlayersRowView(int Seat, string Name, string Detail, string? Right, ImmutableArray<string> Badges, RowActions Actions, bool Highlight)
{
    /// <summary>The name of the seat's home, or null when the seat has none.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side in the question that Give to AI asks.</para>
    /// <para>When to use: Read by <see cref="HandToAiText"/>.</para>
    /// <para>Expected outcome: The home region's display name of a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? HomeName { get; init; }
}
