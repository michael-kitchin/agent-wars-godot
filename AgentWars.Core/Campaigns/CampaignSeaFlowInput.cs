using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>What the sea routes of a campaign need.</summary>
/// <remarks>
/// <para>Purpose: Ports the argument object of <c>campaignSeaRoutesForState</c>.</para>
/// <para>When to use: Built when a campaign objective is resolved or overridden.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CampaignSeaFlowInput
{
    /// <summary>The map</summary>
    /// <remarks>
    /// <para>Purpose: Holds the terrain.</para>
    /// <para>When to use: Read when the routes are measured.</para>
    /// <para>Expected outcome: The match's map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required GameMap Map { get; init; }

    /// <summary>The match</summary>
    /// <remarks>
    /// <para>Purpose: Holds the units and control. Lift planning reads every unit of it, as the reference does.</para>
    /// <para>When to use: Read when the routes are measured.</para>
    /// <para>Expected outcome: The match before the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The commander's seat</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat that plans the lift.</para>
    /// <para>When to use: Read when the routes are measured.</para>
    /// <para>Expected outcome: A seat of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Seat { get; init; }

    /// <summary>The known enemy cities</summary>
    /// <remarks>
    /// <para>Purpose: The targets a lift could go to.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: The cities of the campaign choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<CampaignCity> Cities { get; init; }

    /// <summary>The land steps from the nearest ground unit to each hex</summary>
    /// <remarks>
    /// <para>Purpose: The march from the force to a port.</para>
    /// <para>When to use: Read when the ports are listed.</para>
    /// <para>Expected outcome: The steps within the reach limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> LandStepsFromForce { get; init; }

    /// <summary>The land steps of the force to each city</summary>
    /// <remarks>
    /// <para>Purpose: A city the force can walk to is not a sea target.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: No entry for a city the force cannot walk to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<HexCell, int> ForceLandStepsByCity { get; init; }

    /// <summary>A city that is tested whatever its rank</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the stored target in the test.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: Null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? MustTest { get; init; }

    /// <summary>A city that is left out</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a skipped target out of the test.</para>
    /// <para>When to use: Read when the routes are chosen.</para>
    /// <para>Expected outcome: Null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Skip { get; init; }
}
