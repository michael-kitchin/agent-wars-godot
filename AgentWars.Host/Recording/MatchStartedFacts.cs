using System.Collections.Immutable;

namespace AgentWars.Host.Recording;

/// <summary>The facts of the start of a match or of a load.</summary>
/// <remarks>
/// <para>Purpose: Says which build and map wrote the file, and whether the file holds full detail.</para>
/// <para>When to use: The payload of <c>match_started</c> and <c>match_loaded</c>.</para>
/// <para>Expected outcome: No path, key or name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Version">The program version.</param>
/// <param name="MapId">The map.</param>
/// <param name="FullDetail">Whether the file holds every prompt, reply and random draw.</param>
/// <param name="HandedOver">The numbers of the seats that changed hands for this load, or none.</param>
public sealed record MatchStartedFacts(string Version, string MapId, bool FullDetail, ImmutableArray<int> HandedOver);
