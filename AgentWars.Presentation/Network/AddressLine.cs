namespace AgentWars.Presentation.Network;

/// <summary>One address that players can join by, ready to copy.</summary>
/// <remarks>
/// <para>Purpose: The text of the invite panel's address field and of Copy.</para>
/// <para>When to use: Built by <see cref="OpenToPlayersModel"/>.</para>
/// <para>Expected outcome: An immutable record. An IPv6 address is in brackets.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The address with the port.</param>
public sealed record AddressLine(string Text);
