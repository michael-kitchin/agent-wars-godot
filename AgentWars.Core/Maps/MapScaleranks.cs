namespace AgentWars.Core.Maps;

/// <summary>The highest scalerank of each kind of city feature that a map counts.</summary>
/// <remarks>
/// <para>Purpose: Says which rows of the packs count as urban, airport, seaport and labeled city.</para>
/// <para>When to use: Pass it with the profile of a map.</para>
/// <para>Expected outcome: Four scalerank limits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UrbanOverlay">The highest scalerank of an urban overlay.</param>
/// <param name="Airport">The highest scalerank of a major airport.</param>
/// <param name="Seaport">The highest scalerank of a major seaport.</param>
/// <param name="CityLabel">The highest scalerank of a labeled city.</param>
public sealed record MapScaleranks(int UrbanOverlay, int Airport, int Seaport, int CityLabel);
