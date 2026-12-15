using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Tooltips;

/// <summary>What is known of where a unit was born.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="BonusesTip"/>, kept apart from any unit so that a unit of another side can use it once the host sends its birthplace.</para>
/// <para>When to use: Build one for each unit whose origin the viewer may know.</para>
/// <para>Expected outcome: An immutable value. A part that is not known is null or empty and its row is left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Place">The words that name the birth place, or null.</param>
/// <param name="FlagCode">The code of the origin flag, or null.</param>
/// <param name="Terrain">The terrain of the birth hex, or null.</param>
/// <param name="WeatherTags">The weather states that the unit is used to.</param>
/// <param name="Advanced">Whether the unit was built in an advanced place, or null when the tier is not known.</param>
public sealed record BirthFacts(string? Place, string? FlagCode, TerrainKind? Terrain, ImmutableArray<WeatherState> WeatherTags, bool? Advanced);
