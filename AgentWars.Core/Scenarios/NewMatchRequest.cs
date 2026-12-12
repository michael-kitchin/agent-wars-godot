using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Scenarios;

/// <summary>A request to start a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the settings, one request for each seat in seat order, and an optional seed.</para>
/// <para>When to use: When the host creates a match.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Settings">The match settings.</param>
/// <param name="Seats">The seats in the order the host gives, where the first is seat 1.</param>
/// <param name="Seed">The match seed, or null to draw one.</param>
public sealed record NewMatchRequest(MatchSettings Settings, ImmutableArray<SeatRequest> Seats, uint? Seed);
