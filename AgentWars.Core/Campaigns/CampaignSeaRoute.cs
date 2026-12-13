using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>A sea route to a city.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CampaignSeaRoute</c>: the port a lift sails from, the hex it lands on and the steps the whole trip counts.</para>
/// <para>When to use: Made by <see cref="CampaignSeaRules.ChooseRoutes"/> and read by the campaign choice.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="City">The city the lift goes to.</param>
/// <param name="Port">The port the force musters at.</param>
/// <param name="Landing">The hex the force lands on.</param>
/// <param name="SeaSteps">The land steps to the port, the sailing turns and the loading and landing penalty.</param>
public sealed record CampaignSeaRoute(HexCell City, HexCell Port, HexCell Landing, int SeaSteps);
