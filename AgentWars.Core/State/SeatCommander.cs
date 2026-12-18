using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.State;

/// <summary>The model settings of an AI seat, without any key.</summary>
/// <remarks>
/// <para>Purpose: Lets a match file say which model led an AI seat, so a load can lead it again when a key is at hand. It has no place for a key.</para>
/// <para>When to use: In <see cref="MatchSeat.Commander"/>, copied in from the running session just before a write.</para>
/// <para>Expected outcome: An immutable value. Null on a seat means a scripted commander.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ModelId">The model's ID, or null for a scripted commander.</param>
/// <param name="Effort">The reasoning effort, or null for the default.</param>
/// <param name="Sort">How the provider is sorted.</param>
public sealed record SeatCommander(string? ModelId, string? Effort, ProviderSort Sort);
