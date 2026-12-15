namespace AgentWars.Godot.Chrome;

/// <summary>What the client answers when the player enters a key.</summary>
/// <remarks>
/// <para>Purpose: The popover shows dots for a key that is there and one line saying where it is kept, or that the text was refused. It never learns the key.</para>
/// <para>When to use: As the return value of the popover's key handler.</para>
/// <para>Expected outcome: The row's key state after the entry, and the line to show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HasKey">Whether the row has a key now.</param>
/// <param name="Note">The line to show under the key field, or an empty text.</param>
internal sealed record KeyReply(bool HasKey, string Note);
