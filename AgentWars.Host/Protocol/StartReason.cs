namespace AgentWars.Host.Protocol;

/// <summary>One fact that holds the start back.</summary>
/// <remarks>
/// <para>Purpose: Carries a reason code with the seat and the player it is about, and no sentence.</para>
/// <para>When to use: In the lobby state.</para>
/// <para>Expected outcome: The client words it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Code">The reason.</param>
/// <param name="Seat">The seat it is about, or 0 when it is about the match.</param>
/// <param name="Name">The name of the player it is about, or null.</param>
public sealed record StartReason(StartReasonCode Code, int Seat, string? Name);
