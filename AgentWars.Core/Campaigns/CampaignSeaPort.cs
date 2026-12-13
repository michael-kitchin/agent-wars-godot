using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>A port a campaign lift could muster at.</summary>
/// <remarks>
/// <para>Purpose: Pairs a port with the land steps the force needs to reach it.</para>
/// <para>When to use: Made by the sea flow and read by <see cref="CampaignSeaRules.ChooseRoutes"/>.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The port hex.</param>
/// <param name="LandSteps">The land steps from the force to the port.</param>
public sealed record CampaignSeaPort(HexCell Cell, int LandSteps);
