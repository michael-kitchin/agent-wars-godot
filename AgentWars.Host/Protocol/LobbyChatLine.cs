namespace AgentWars.Host.Protocol;

/// <summary>One line of the lobby chat.</summary>
/// <remarks>
/// <para>Purpose: Pairs a name with a text.</para>
/// <para>When to use: In a chat update.</para>
/// <para>Expected outcome: Shown as it is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The name of the player.</param>
/// <param name="Text">The text, at most 300 characters.</param>
public sealed record LobbyChatLine(string From, string Text);
