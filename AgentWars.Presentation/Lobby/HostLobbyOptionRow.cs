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
public sealed record HostLobbyOptionRow(string Key, string Label, string Value, string Tip, bool Editable, bool IsNew);
