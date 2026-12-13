using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Chooses a campaign target when one enemy is left.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignLastEnemyTarget.ts</c>. With one enemy left and the last-side-standing rule, only its home matters, so the target is the city nearest its home unless a city in its home is in reach.</para>
/// <para>When to use: When the engine picks a new campaign target.</para>
/// <para>Expected outcome: A city hex, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignLastEnemyTarget
{
    /// <summary>Gives the home hexes of the last enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>lastEnemyHomeHexesForState</c>.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The hexes, or null when more than one enemy is left, the match is scored by city hexes at the turn limit, or the home is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static ImmutableArray<HexCell>? HomeHexes(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        SeatId[] enemies = [.. CampaignPactPartners.ActiveOthers(state, seat)];
        if (state.Settings.Victory.Rule == VictoryRule.MostCityHexesAtTurnLimit || enemies.Length != 1)
        {
            return null;
        }

        ImmutableArray<HexCell> home = state.Seats.First(candidate => candidate.Id == enemies[0]).Home.Hexes;
        return home.IsEmpty ? null : home;
    }

    /// <summary>Tells whether a city in the last enemy's home is in reach.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>lastEnemyHomeCityInReach</c>.</para>
    /// <para>When to use: When the last-enemy target is chosen.</para>
    /// <para>Expected outcome: True when the home is known and one of its cities can be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cities">The candidate cities.</param>
    /// <param name="landStepsFromForce">The land steps of the force to each city.</param>
    /// <param name="seaSteps">The sea steps to each city.</param>
    /// <param name="homeHexes">The last enemy's home, or null.</param>
    public static bool HomeCityInReach(IEnumerable<CampaignCity> cities, IReadOnlyDictionary<HexCell, int> landStepsFromForce, IReadOnlyDictionary<HexCell, int> seaSteps, ImmutableArray<HexCell>? homeHexes)
    {
        ArgumentNullException.ThrowIfNull(cities);
        return homeHexes is not null && cities.Any(city => city.InEnemyHome && CampaignTargetSelection.ReachSteps(city, landStepsFromForce, seaSteps) is not null);
    }

    /// <summary>Picks the target when one enemy is left.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseLastEnemyCampaignTarget</c>. Without a known home, or with one of its cities in reach, the ordinary choice is used. Otherwise the city fewest hops from the home wins, ties going to the usual order.</para>
    /// <para>When to use: When the engine picks a new target.</para>
    /// <para>Expected outcome: A city hex, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cities">The candidate cities.</param>
    /// <param name="landStepsFromForce">The land steps of the force to each city.</param>
    /// <param name="seaSteps">The sea steps to each city.</param>
    /// <param name="homeHexes">The last enemy's home, or null.</param>
    /// <param name="hops">Measures hops.</param>
    public static HexCell? Choose(IReadOnlyList<CampaignCity> cities, IReadOnlyDictionary<HexCell, int> landStepsFromForce, IReadOnlyDictionary<HexCell, int> seaSteps, ImmutableArray<HexCell>? homeHexes, HopDistance hops)
    {
        ArgumentNullException.ThrowIfNull(cities);
        ArgumentNullException.ThrowIfNull(hops);
        GameLog.Debug("Choosing the target against the last enemy among {0} cities", cities.Count);
        if (homeHexes is not { } home || HomeCityInReach(cities, landStepsFromForce, seaSteps, homeHexes))
        {
            return CampaignTargetSelection.ChooseTarget(cities, landStepsFromForce, seaSteps);
        }

        (CampaignCity City, int Steps, int Hops)? best = null;
        foreach (CampaignCity city in cities)
        {
            if (CampaignTargetSelection.ReachSteps(city, landStepsFromForce, seaSteps) is not { } steps || NearestHops(city.Cell, home, hops) is not { } toHome)
            {
                continue;
            }

            if (best is not { } held || toHome < held.Hops || (toHome == held.Hops && CampaignTargetSelection.Better(city, steps, held.City, held.Steps)))
            {
                best = (city, steps, toHome);
            }
        }

        return best?.City.Cell ?? CampaignTargetSelection.ChooseTarget(cities, landStepsFromForce, seaSteps);
    }

    /// <summary>Gives the hops from a city to the nearest home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>hopsToHome</c>.</para>
    /// <para>When to use: When cities are ranked by their nearness to the last enemy's home.</para>
    /// <para>Expected outcome: The fewest hops, or null when none can be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The city.</param>
    /// <param name="homeHexes">The home hexes.</param>
    /// <param name="hops">Measures hops.</param>
    private static int? NearestHops(HexCell from, ImmutableArray<HexCell> homeHexes, HopDistance hops)
    {
        int? best = null;
        foreach (HexCell home in homeHexes)
        {
            if (hops(from, home) is { } distance && (best is null || distance < best))
            {
                best = distance;
            }
        }

        return best;
    }
}
