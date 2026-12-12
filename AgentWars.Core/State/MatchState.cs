using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;

namespace AgentWars.Core.State;

/// <summary>The state of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the map ID, seed, settings, seats and units, and the turn, phase, control, infrastructure and result. Only the host changes it. A hex that nobody controls has no entry in <see cref="Control"/>, and that is not the same as Neutral control.</para>
/// <para>When to use: Make one with <c>MatchSetup.Create</c> and change it only through the turn lifecycle and the rules.</para>
/// <para>Expected outcome: An immutable record. The host still plays the stub game, and this type lives beside it until orders and fog exist.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The ID of the map.</param>
/// <param name="Seed">The match seed.</param>
/// <param name="Settings">The match settings.</param>
/// <param name="Seats">The seats in seat order.</param>
/// <param name="Units">The units, seat 1's first.</param>
public sealed record MatchState(string MapId, uint Seed, MatchSettings Settings, ImmutableArray<MatchSeat> Seats, ImmutableArray<MatchUnit> Units)
{
    /// <summary>The current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Starts at 1 and goes up when a turn finishes.</para>
    /// <para>When to use: By the lifecycle and the outcome rules.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnNumber { get; init; } = 1;

    /// <summary>Where the match is in its turn.</summary>
    /// <remarks>
    /// <para>Purpose: Starts in planning.</para>
    /// <para>When to use: By the lifecycle.</para>
    /// <para>Expected outcome: The phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchPhase Phase { get; init; } = MatchPhase.Planning;

    /// <summary>Who controls each hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that nobody controls has no entry, and a Neutral entry means the units of a knocked-out side hold it.</para>
    /// <para>When to use: By the outcome rules.</para>
    /// <para>Expected outcome: A sorted map from hex to owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, Owner> Control { get; init; } = ImmutableSortedDictionary<HexCell, Owner>.Empty;

    /// <summary>What each hex has now.</summary>
    /// <remarks>
    /// <para>Purpose: Starts as a copy of the map's infrastructure and falls when cities are destroyed.</para>
    /// <para>When to use: By the city hex count and the home rules.</para>
    /// <para>Expected outcome: A sorted map from hex to counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, HexInfrastructure> Infrastructure { get; init; } = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty;

    /// <summary>The result of an ended match.</summary>
    /// <remarks>
    /// <para>Purpose: Set when the match ends.</para>
    /// <para>When to use: By the lifecycle.</para>
    /// <para>Expected outcome: Null while the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchResult? Result { get; init; }
}
