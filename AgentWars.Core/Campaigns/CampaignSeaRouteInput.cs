using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Campaigns;

/// <summary>What the choice of sea routes needs.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CampaignSeaRouteArgs</c>. The measuring functions are passed in, so the rules can be tested without a map.</para>
/// <para>When to use: Built by <see cref="CampaignSeaFlow"/> and read by <see cref="CampaignSeaRules.ChooseRoutes"/>.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignSeaRouteInput
{
    /// <summary>The known enemy cities</summary>
    /// <remarks>
    /// <para>Purpose: The targets a lift could go to.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: The cities of the campaign choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignCity> Cities { get; init; }

    /// <summary>The land steps of the force to each city</summary>
    /// <remarks>
    /// <para>Purpose: A city the force can walk to is not a sea target.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: No entry for a city the force cannot walk to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity { get; init; }

    /// <summary>The ports, nearest first</summary>
    /// <remarks>
    /// <para>Purpose: Where a lift could muster.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: At most <see cref="CampaignSeaConstants.SeaPortLimit"/> ports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignSeaPort> Ports { get; init; }

    /// <summary>Measures a sailing in turns</summary>
    /// <remarks>
    /// <para>Purpose: Gives the turns from a port to a landing hex.</para>
    /// <para>When to use: Called for each port and landing.</para>
    /// <para>Expected outcome: Null when no sailing exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, HexCell, int?> SailTurns { get; init; }

    /// <summary>Lists the hexes a force could land on beside a city</summary>
    /// <remarks>
    /// <para>Purpose: The landing candidates of a city.</para>
    /// <para>When to use: Called for each city.</para>
    /// <para>Expected outcome: The hexes in code order, empty when none is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, ImmutableArray<HexCell>> LandingHexes { get; init; }

    /// <summary>Measures the hop distance of two hexes</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the landing hexes by their nearness to a port.</para>
    /// <para>When to use: Called for each port and landing.</para>
    /// <para>Expected outcome: Null when no distance is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HopDistance HopDistance { get; init; }

    /// <summary>Counts the enemy units near a city</summary>
    /// <remarks>
    /// <para>Purpose: The defenders a lift must beat.</para>
    /// <para>When to use: Called for each tested city.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, int> DefendersNear { get; init; }

    /// <summary>Counts the enemy ground units that could reach a city in time</summary>
    /// <remarks>
    /// <para>Purpose: The reinforcers a lift must beat.</para>
    /// <para>When to use: Called for each tested city with the turns the lift needs.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, int, int> ReinforcersFor { get; init; }

    /// <summary>The ground units the lift force would carry</summary>
    /// <remarks>
    /// <para>Purpose: A lift must carry at least the required units.</para>
    /// <para>When to use: Compared with the units a city needs.</para>
    /// <para>Expected outcome: 0 when no force could sail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LiftCapacity { get; init; }

    /// <summary>A city that is tested whatever its rank</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the stored target in the test.</para>
    /// <para>When to use: Read when the tested cities are chosen.</para>
    /// <para>Expected outcome: Null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? MustTest { get; init; }

    /// <summary>A city that is left out</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a skipped target out of the test.</para>
    /// <para>When to use: Read when the tested cities are chosen.</para>
    /// <para>Expected outcome: Null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Skip { get; init; }
}
