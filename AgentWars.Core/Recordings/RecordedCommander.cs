using AgentWars.Core.Seats;

namespace AgentWars.Core.Recordings;

/// <summary>What a recording holds about one AI seat's commander.</summary>
/// <remarks>
/// <para>Purpose: The replay's standings print each seat's model, effort, consultations, thinking time and cost. These are facts only: no key flag, prompt, reply or message is read.</para>
/// <para>When to use: In <see cref="MatchRecording.Commanders"/>.</para>
/// <para>Expected outcome: An immutable value. Missing, negative or unreadable numbers are 0, and a blank model or effort is null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="ModelId">The model's ID, or null when the seat had no model.</param>
/// <param name="Effort">The reasoning effort, or null.</param>
/// <param name="CostUsd">What the seat's model cost, in US dollars.</param>
/// <param name="Consultations">How many consultations finished.</param>
/// <param name="ThinkTime">How long the model spent thinking.</param>
public sealed record RecordedCommander(SeatId Seat, string? ModelId, string? Effort, double CostUsd, int Consultations, TimeSpan ThinkTime);
