using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Finds the cities a campaign lift could reach.</summary>
/// <remarks>
/// <para>Purpose: Stands in for <c>campaignSeaRoutesForState</c> until the sea rules are ported. The land rules ask it for sea steps.</para>
/// <para>When to use: When a campaign objective is resolved or overridden.</para>
/// <para>Expected outcome: No city is reachable by sea.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignSeaFlow
{
    /// <summary>Gives the sea steps to each city a lift could reach.</summary>
    /// <remarks>
    /// <para>Purpose: The one place the land rules ask for sea routes.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: An empty map for now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="mustTest">A city that is tested whatever its rank.</param>
    /// <param name="skip">A city that is left out.</param>
    public static IReadOnlyDictionary<HexCell, int> SeaStepsByCity(GameMap map, MatchState state, SeatId seat, HexCell? mustTest, HexCell? skip)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return ImmutableDictionary<HexCell, int>.Empty;
    }
}
