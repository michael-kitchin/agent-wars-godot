namespace AgentWars.Presentation.Players;

/// <summary>This client's connection, as a banner needs it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="MatchBanners"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">Where the connection is.</param>
/// <param name="Attempt">The attempt number while reconnecting.</param>
/// <param name="MaxAttempts">How many attempts there are.</param>
/// <param name="Cause">Why the connection ended for good, or null while it has not.</param>
public sealed record BannerConnection(ConnectionStateInput State, int Attempt, int MaxAttempts, ConnectionEndCause? Cause);
