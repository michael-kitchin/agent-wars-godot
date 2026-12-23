using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Campaigns;

/// <summary>A hex with city cells, as the commander knows it.</summary>
/// <remarks>
/// <para>Purpose: One row of the infrastructure the commander may use to find enemy cities.</para>
/// <para>When to use: Passed to <see cref="CampaignTargetSelection.KnownCities"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="UrbanCells">How many city cells it has.</param>
/// <param name="FortifiedCount">How many of them are fortified, as far as the commander knows.</param>
public readonly record struct CityRow(HexCell Cell, int UrbanCells, int FortifiedCount);

/// <summary>What the commander knows about who holds the cities.</summary>
/// <remarks>
/// <para>Purpose: Keeps the city finder to few arguments.</para>
/// <para>When to use: Built once for each consultation.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ActiveEnemies">The seats still in the match other than the commander's.</param>
/// <param name="Rows">The hexes with city cells.</param>
/// <param name="Controllers">Who controls each hex the commander knows the controller of.</param>
/// <param name="Explored">The hexes the commander has explored.</param>
/// <param name="HomeSeats">The seat whose home each hex is, left out for a hex in several homes.</param>
/// <param name="PactPartners">The seats with an active pact with the commander.</param>
public sealed record KnownCitiesInput(
    IReadOnlySet<SeatId> ActiveEnemies,
    IEnumerable<CityRow> Rows,
    IReadOnlyDictionary<HexCell, SeatId> Controllers,
    IReadOnlySet<HexCell> Explored,
    IReadOnlyDictionary<HexCell, SeatId> HomeSeats,
    IReadOnlySet<SeatId> PactPartners);

/// <summary>The limits of choosing a campaign target.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignTargetSelection
{
    /// <summary>The most land steps that a city may be from half the ground units to count as reachable by land</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLandSteps = 12;

    /// <summary>The most land steps from a staging hex to the target that still count; the nearest staging hex must be at least this far</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the staging choice.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int StagingMinSteps = 2;

    /// <summary>The share of ground units that the target must be reachable by</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the force count.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double LandForceShare = 0.5;

    /// <summary>The score weight of a city that its home side holds</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the score.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int EnemyHomeWeight = 2;

    /// <summary>The score weight of a city whose holder is close to knockout</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the score.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FinishingWeight = 3;

    /// <summary>The known fortified cells that add one step of penalty to a city's score</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the score.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FortificationsPerPenaltyStep = 4;

    /// <summary>Finds the enemy cities the commander knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>knownCampaignCities</c>. An explored hex belongs to its known controller, and an unexplored one to the seat whose home it is. Only active enemies count. A holder with at most <see cref="CityHexes.NearKnockoutMax"/> cities and no pact is near knockout.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The cities in the order of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static ImmutableArray<CampaignCity> KnownCities(KnownCitiesInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Finding the known campaign cities");
        List<CampaignCity> cities = [];
        foreach (CityRow row in input.Rows)
        {
            if (row.UrbanCells <= 0)
            {
                continue;
            }

            bool explored = input.Explored.Contains(row.Cell);
            SeatId? homeSeat = input.HomeSeats.TryGetValue(row.Cell, out SeatId home) ? home : null;
            SeatId? owner = explored ? (input.Controllers.TryGetValue(row.Cell, out SeatId controller) ? controller : null) : homeSeat;
            if (owner is not { } holder || !input.ActiveEnemies.Contains(holder))
            {
                continue;
            }

            cities.Add(new CampaignCity { Cell = row.Cell, UrbanCells = row.UrbanCells, Owner = holder, InEnemyHome = homeSeat is { } homeOwner && input.ActiveEnemies.Contains(homeOwner), HeldByHomeSide = homeSeat == holder, OwnerNearKnockout = false, KnownFortifiedCount = explored ? Math.Max(0, row.FortifiedCount) : 0, HeldByPactPartner = false });
        }

        Dictionary<SeatId, int> counts = cities.GroupBy(city => city.Owner).ToDictionary(group => group.Key, group => group.Count());
        return [.. cities.Select(city => city with { OwnerNearKnockout = counts[city.Owner] <= CityHexes.NearKnockoutMax && !input.PactPartners.Contains(city.Owner), HeldByPactPartner = input.PactPartners.Contains(city.Owner) })];
    }

    /// <summary>Gives a city's weight in the target score.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignCityWeight</c>: doubled for a city its home side holds, tripled when its holder is near knockout.</para>
    /// <para>When to use: When cities are scored.</para>
    /// <para>Expected outcome: 1, 2, 3 or 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The city.</param>
    public static int CityWeight(CampaignCity city)
    {
        ArgumentNullException.ThrowIfNull(city);
        return (city.HeldByHomeSide ? EnemyHomeWeight : 1) * (city.OwnerNearKnockout ? FinishingWeight : 1);
    }

    /// <summary>Scores a city for the target choice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>scoreCampaignCity</c>.</para>
    /// <para>When to use: Where a score is shown or compared by value.</para>
    /// <para>Expected outcome: City cells times weight, over the steps plus two and the fortification factor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The city.</param>
    /// <param name="landSteps">The steps to reach it.</param>
    public static double Score(CampaignCity city, int landSteps)
    {
        ArgumentNullException.ThrowIfNull(city);
        return city.UrbanCells * CityWeight(city) / ((landSteps + 2) * (1 + (double)city.KnownFortifiedCount / FortificationsPerPenaltyStep));
    }

    /// <summary>Tells whether one city scores strictly higher than another.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignScoreBeats</c> with whole numbers, so no rounding decides a tie.</para>
    /// <para>When to use: When the target is chosen.</para>
    /// <para>Expected outcome: True when the first city's score is greater.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The first city.</param>
    /// <param name="steps">The steps to reach it.</param>
    /// <param name="other">The second city.</param>
    /// <param name="otherSteps">The steps to reach it.</param>
    public static bool ScoreBeats(CampaignCity city, int steps, CampaignCity other, int otherSteps)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(other);
        long left = (long)city.UrbanCells * CityWeight(city) * (otherSteps + 2) * (FortificationsPerPenaltyStep + other.KnownFortifiedCount);
        long right = (long)other.UrbanCells * CityWeight(other) * (steps + 2) * (FortificationsPerPenaltyStep + city.KnownFortifiedCount);
        return left > right;
    }

    /// <summary>Gives the steps to reach a city by land, or else by sea.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignReachSteps</c>.</para>
    /// <para>When to use: When cities are compared for the target.</para>
    /// <para>Expected outcome: The land steps within <see cref="MaxLandSteps"/>, else the sea steps within <see cref="CampaignSeaConstants.MaxSeaSteps"/>, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The city.</param>
    /// <param name="landStepsFromForce">The land steps of the force to each city.</param>
    /// <param name="seaSteps">The sea steps to each city, if any.</param>
    public static int? ReachSteps(CampaignCity city, IReadOnlyDictionary<HexCell, int> landStepsFromForce, IReadOnlyDictionary<HexCell, int>? seaSteps = null)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(landStepsFromForce);
        if (landStepsFromForce.TryGetValue(city.Cell, out int land) && land <= MaxLandSteps)
        {
            return land;
        }

        return seaSteps is not null && seaSteps.TryGetValue(city.Cell, out int sea) && sea <= CampaignSeaConstants.MaxSeaSteps ? sea : null;
    }

    /// <summary>Picks the best city to campaign against.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseCampaignTarget</c>. A city beats the best so far on score, then on fewer steps, then on the lower hex.</para>
    /// <para>When to use: When the engine picks a new target.</para>
    /// <para>Expected outcome: The city's hex, or null when none is in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cities">The candidates.</param>
    /// <param name="landStepsFromForce">The land steps of the force to each city.</param>
    /// <param name="seaSteps">The sea steps to each city, if any.</param>
    public static HexCell? ChooseTarget(IEnumerable<CampaignCity> cities, IReadOnlyDictionary<HexCell, int> landStepsFromForce, IReadOnlyDictionary<HexCell, int>? seaSteps = null)
    {
        ArgumentNullException.ThrowIfNull(cities);
        (CampaignCity City, int Steps)? best = null;
        foreach (CampaignCity city in cities)
        {
            if (ReachSteps(city, landStepsFromForce, seaSteps) is not { } steps)
            {
                continue;
            }

            if (best is not { } held || Better(city, steps, held.City, held.Steps))
            {
                best = (city, steps);
            }
        }

        return best?.City.Cell;
    }

    /// <summary>Tells whether a city is a better target than the best so far.</summary>
    /// <remarks>
    /// <para>Purpose: The order of <c>chooseCampaignTarget</c> and the last-enemy choice: the higher score, else the fewer steps, else the lower hex.</para>
    /// <para>When to use: When two cities are compared.</para>
    /// <para>Expected outcome: True when the first city wins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The new city.</param>
    /// <param name="steps">Its steps.</param>
    /// <param name="best">The best so far.</param>
    /// <param name="bestSteps">Its steps.</param>
    internal static bool Better(CampaignCity city, int steps, CampaignCity best, int bestSteps) =>
        ScoreBeats(city, steps, best, bestSteps)
        || (!ScoreBeats(best, bestSteps, city, steps) && (steps < bestSteps || (steps == bestSteps && Comparer<HexCell>.Default.Compare(city.Cell, best.Cell) < 0)));

    /// <summary>Gives how many ground units the target must be reachable by.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLandForce</c>: half the ground units, rounded up.</para>
    /// <para>When to use: When the force's steps to each city are measured.</para>
    /// <para>Expected outcome: A whole number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groundUnitCount">How many ground units the seat has.</param>
    public static int LandForce(int groundUnitCount) => (int)Math.Ceiling(groundUnitCount * LandForceShare);

    /// <summary>Gives the steps that a force of a given size needs to reach a city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>forceLandSteps</c>: the distance of the unit that makes up the force, counting from the nearest.</para>
    /// <para>When to use: For each city.</para>
    /// <para>Expected outcome: The force-th smallest distance, or null when too few units reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distances">The distances of the units that reach the city.</param>
    /// <param name="force">The force size.</param>
    public static int? ForceLandSteps(IReadOnlyList<int> distances, int force)
    {
        ArgumentNullException.ThrowIfNull(distances);
        return force <= 0 || distances.Count < force ? null : distances.Order().ElementAt(force - 1);
    }

    /// <summary>Measures every city's steps for the force.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>forceLandStepsByCity</c>.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The steps for each city the force reaches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cities">The cities to measure.</param>
    /// <param name="unitCells">Where the ground units stand.</param>
    /// <param name="landStepsFromCity">Measures the land steps from one city.</param>
    /// <param name="force">The force size.</param>
    public static IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity(IEnumerable<HexCell> cities, IReadOnlyList<HexCell> unitCells, Func<HexCell, IReadOnlyDictionary<HexCell, int>> landStepsFromCity, int force)
    {
        ArgumentNullException.ThrowIfNull(cities);
        ArgumentNullException.ThrowIfNull(unitCells);
        ArgumentNullException.ThrowIfNull(landStepsFromCity);
        Dictionary<HexCell, int> steps = [];
        foreach (HexCell city in cities)
        {
            IReadOnlyDictionary<HexCell, int> fromCity = landStepsFromCity(city);
            int[] distances = [.. unitCells.Where(fromCity.ContainsKey).Select(cell => fromCity[cell])];
            if (ForceLandSteps(distances, force) is { } reached)
            {
                steps[city] = reached;
            }
        }

        return steps;
    }

    /// <summary>Picks the hex the force assembles on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseStagingHex</c>: the hex the commander holds that is at least <see cref="StagingMinSteps"/> from the target, nearest the target, then nearest the force, then the lower hex.</para>
    /// <para>When to use: When a campaign is chosen or its staging hex is lost.</para>
    /// <para>Expected outcome: A hex, or null when none qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ownControlledLandHexes">The land hexes the commander controls.</param>
    /// <param name="landStepsFromTarget">The land steps from the target.</param>
    /// <param name="landStepsFromForce">The land steps from the force.</param>
    public static HexCell? ChooseStagingHex(IEnumerable<HexCell> ownControlledLandHexes, IReadOnlyDictionary<HexCell, int> landStepsFromTarget, IReadOnlyDictionary<HexCell, int> landStepsFromForce)
    {
        ArgumentNullException.ThrowIfNull(ownControlledLandHexes);
        ArgumentNullException.ThrowIfNull(landStepsFromTarget);
        ArgumentNullException.ThrowIfNull(landStepsFromForce);
        (HexCell Cell, int ToTarget, int FromForce)? best = null;
        foreach (HexCell cell in ownControlledLandHexes)
        {
            if (!landStepsFromTarget.TryGetValue(cell, out int toTarget) || !landStepsFromForce.TryGetValue(cell, out int fromForce) || toTarget < StagingMinSteps)
            {
                continue;
            }

            if (best is not { } held
                || toTarget < held.ToTarget
                || (toTarget == held.ToTarget && (fromForce < held.FromForce || (fromForce == held.FromForce && Comparer<HexCell>.Default.Compare(cell, held.Cell) < 0))))
            {
                best = (cell, toTarget, fromForce);
            }
        }

        return best?.Cell;
    }
}
