using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>A hex that a seat lost to another owner.</summary>
/// <remarks>
/// <para>Purpose: A seat knows it lost a hex because it controlled it, but it learns who took the hex only when it knows the controller.</para>
/// <para>When to use: In <see cref="TurnReport.Lost"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="TakenBy">The new controller, or null when the seat does not know it.</param>
public readonly record struct LostHex(HexCell Cell, Owner? TakenBy);

/// <summary>What one seat may know about how a turn went.</summary>
/// <remarks>
/// <para>Purpose: Holds the seat's own production, hires, desertions and control changes, and nothing about the other seats.</para>
/// <para>When to use: In <see cref="TurnResult.Reports"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Production">What the seat built, which caps it reached, what it paused and the credits it earned.</param>
/// <param name="Hired">The units the seat raised or rehired.</param>
/// <param name="HiresUnfilled">The hire orders that filled no unit.</param>
/// <param name="Refunded">The reserved credits that went back to the seat.</param>
/// <param name="Deserted">The mercenaries that left the seat, in text order.</param>
/// <param name="Gained">The hexes the seat took, in hex order.</param>
/// <param name="Lost">The hexes the seat lost, in hex order.</param>
public sealed record TurnReport(
    SeatId Seat,
    ProductionReport Production,
    int Hired,
    int HiresUnfilled,
    int Refunded,
    ImmutableArray<UnitId> Deserted,
    ImmutableArray<HexCell> Gained,
    ImmutableArray<LostHex> Lost)
{
    /// <summary>Gets what the seat may know about the fights of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Its losses, the losses it may know of others, damage, missile strikes, fortifications, ferries, drops and head-on holds.</para>
    /// <para>When to use: By the seat's briefing and its view.</para>
    /// <para>Expected outcome: An empty report when nothing was fought.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CombatReport Combat { get; init; } = CombatReport.Empty;

    /// <summary>Gets the seat's own units that were repaired at the end of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: With step losses on, a damaged unit in its side's city regains a hit for a price.</para>
    /// <para>When to use: By the seat's report.</para>
    /// <para>Expected outcome: Empty with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RepairedUnit> Repaired { get; init; } = [];

    /// <summary>Gets the seat's own units that lost a step to the weather.</summary>
    /// <remarks>
    /// <para>Purpose: Names the units weather attrition wore down, with the die that did it.</para>
    /// <para>When to use: By the seat's report.</para>
    /// <para>Expected outcome: Empty with step losses or the weather bonus off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<WeatherStepLoss> Weathered { get; init; } = [];
}

/// <summary>The result of resolving a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the new match state and one report for each seat.</para>
/// <para>When to use: As the result of <see cref="StrategicTurn.Resolve"/>.</para>
/// <para>Expected outcome: An immutable value. The reports follow the order of the seats in the state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the turn.</param>
/// <param name="Reports">One report for each seat.</param>
public sealed record TurnResult(MatchState State, ImmutableArray<TurnReport> Reports)
{
    /// <summary>What a commander's events read from the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the units that fought, were lost and marched, for the seats that a model leads.</para>
    /// <para>When to use: By the rules that decide whether a commander is consulted.</para>
    /// <para>Expected outcome: Empty when no seat is led. It is never stored and never sent to a client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnFacts Facts { get; init; } = TurnFacts.Empty;

    /// <summary>What each seat may watch of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends each seat its own playback. It is not on <see cref="TurnReport"/> or <see cref="MatchSeat"/>, because those are saved in match files.</para>
    /// <para>When to use: By the host, after a turn resolves.</para>
    /// <para>Expected outcome: One playback for each seat, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatPlayback> Playbacks { get; init; } = [];

    /// <summary>The playback that hides nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Observers of every side watch the whole turn.</para>
    /// <para>When to use: By the host, for observers.</para>
    /// <para>Expected outcome: Null only for a result that was not built by the strategic turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlayback? FullPlayback { get; init; }

    /// <summary>The missiles that were launched in the turn.</summary>
    /// <remarks>
    /// <para>Purpose: A launch deletes the missile, and the statistics must not count it as a lost unit.</para>
    /// <para>When to use: By the host, when it records the statistics.</para>
    /// <para>Expected outcome: The unit ids of the launched missiles, empty when none was launched. It is never stored and never sent to a client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> SpentMissiles { get; init; } = [];
}
