using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>A sea target that the engine dropped and will not pick again for a while.</summary>
/// <remarks>
/// <para>Purpose: Target choice leaves the city out while the skip is active, and the pair is stored together or not at all.</para>
/// <para>When to use: By the campaign target choice.</para>
/// <para>Expected outcome: The dropped city and the turn it was dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Target">The city that was dropped.</param>
/// <param name="Turn">The turn on which it was dropped.</param>
public sealed record CampaignSkip(HexCell Target, int Turn);
