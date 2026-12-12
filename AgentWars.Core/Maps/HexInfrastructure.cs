namespace AgentWars.Core.Maps;

/// <summary>The city features of one strategic hex.</summary>
/// <remarks>
/// <para>Purpose: Counts the urban, airport and seaport tactical cells of a hex.</para>
/// <para>When to use: In a loaded map and in match state, where bombing lowers the numbers.</para>
/// <para>Expected outcome: Three non-negative counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UrbanCells">The urban tactical cells.</param>
/// <param name="Airports">The tactical cells with a major airport.</param>
/// <param name="Seaports">The tactical cells with a major seaport.</param>
public readonly record struct HexInfrastructure(int UrbanCells, int Airports, int Seaports);
