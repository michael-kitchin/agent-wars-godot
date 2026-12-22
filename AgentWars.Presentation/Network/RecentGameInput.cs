namespace AgentWars.Presentation.Network;

/// <summary>One remembered host, as the client's list of recent games holds it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="RecentGameRows"/>. It carries no token, only whether one is held, so that a screen can never show or log it.</para>
/// <para>When to use: Built field for field from the stored entry by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Host">The host's name or address.</param>
/// <param name="Port">The host's port.</param>
/// <param name="Name">The name the player used there.</param>
/// <param name="LastUsed">When the entry was last used.</param>
/// <param name="HasToken">Whether the player holds a seat there that a token can take back.</param>
public sealed record RecentGameInput(string Host, int Port, string Name, DateTimeOffset LastUsed, bool HasToken);
