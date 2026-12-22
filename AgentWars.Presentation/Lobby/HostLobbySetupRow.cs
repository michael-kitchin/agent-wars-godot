namespace AgentWars.Presentation.Lobby;

/// <summary>One read-only row of the lobby's left column: forces or a game option in words.</summary>
/// <remarks>
/// <para>Purpose: A guest, and the host player between edits, read the game size, the month and the game options as a label and its value.</para>
/// <para>When to use: Built by <see cref="HostLobbySetup"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">A stable name for the row, for the screen to find it.</param>
/// <param name="Label">The row's label.</param>
/// <param name="Value">The value in words.</param>
public sealed record HostLobbySetupRow(string Key, string Label, string Value);
