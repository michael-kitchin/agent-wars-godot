using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>One option row of the lobby's left column.</summary>
/// <remarks>
/// <para>Purpose: A label, the value in words, its tip and whether this client can change it.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">A stable name for the row, for the screen to find it.</param>
/// <param name="Label">The row's label.</param>
/// <param name="Value">The value in words.</param>
/// <param name="Tip">The tip.</param>
/// <param name="Editable">Whether this client can change it.</param>
/// <param name="IsNew">Whether the row is one of the options for several humans, which carry the New mark.</param>
public sealed record HostLobbyOptionRow(string Key, string Label, string Value, string Tip, bool Editable, bool IsNew)
{
    /// <summary>The words of every choice, for a row that is a drop-down. Empty for a row that is a check box.</summary>
    /// <remarks>
    /// <para>Purpose: The host player picks a value from a list, as on the solo screen's Game Options panel.</para>
    /// <para>When to use: When the host player may edit the row.</para>
    /// <para>Expected outcome: Filled by <see cref="HostLobbyModel.Of"/> for the choice rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> Choices { get; init; } = [];

    /// <summary>The index of the current choice in <see cref="Choices"/>.</summary>
    /// <remarks>
    /// <para>Purpose: The drop-down opens on the value that the lobby holds.</para>
    /// <para>When to use: With <see cref="Choices"/>.</para>
    /// <para>Expected outcome: 0 for a check box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Selected { get; init; }
}
