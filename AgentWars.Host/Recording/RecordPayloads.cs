using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Host.Recording;

/// <summary>The type names of the events that the recorder writes.</summary>
/// <remarks>
/// <para>Purpose: Names that the reference has too are the reference's. The others follow the same form.</para>
/// <para>When to use: When an event is recorded or read.</para>
/// <para>Expected outcome: Frozen names, because files hold them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordTypes
{
    /// <summary>A new match began.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first event of a new match's file.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_started</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchStarted = "match_started";

    /// <summary>A saved match was opened again.</summary>
    /// <remarks>
    /// <para>Purpose: Marks where a load went on from the file.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_loaded</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchLoaded = "match_loaded";

    /// <summary>A seat committed its orders.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each seat ordered.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>orders_committed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrdersCommitted = "orders_committed";

    /// <summary>The strategic turn resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the whole playback with its dice.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>strategic_resolution</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrategicResolution = "strategic_resolution";

    /// <summary>What one seat was shown of the resolved turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each seat's own playback and report.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>seat_playback</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SeatPlayback = "seat_playback";

    /// <summary>A tactical battle opened.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the start of a battle.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>battle_started</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleStarted = "battle_started";

    /// <summary>A seat was handed to an AI commander while the match waited.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps who stopped playing, and when.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>seat_handed_over</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SeatHandedOver = "seat_handed_over";

    /// <summary>A match ended by its victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the result with each seat's place and tally.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchEnded = "match_ended";

    /// <summary>The orders of one party for one beat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each party ordered in a beat.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>tactical_orders_committed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TacticalOrdersCommitted = "tactical_orders_committed";

    /// <summary>A beat resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the beat's playback with its dice.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>tactical_resolution</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TacticalResolution = "tactical_resolution";

    /// <summary>A battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reason and the destroyed parents.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>battle_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleEnded = "battle_ended";
}

/// <summary>The facts of the start of a match or of a load.</summary>
/// <remarks>
/// <para>Purpose: Says which build and map wrote the file, and whether the file holds full detail.</para>
/// <para>When to use: The payload of <c>match_started</c> and <c>match_loaded</c>.</para>
/// <para>Expected outcome: No path, key or name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Version">The program version.</param>
/// <param name="MapId">The map.</param>
/// <param name="FullDetail">Whether the file holds every prompt, reply and random draw.</param>
/// <param name="HandedOver">The numbers of the seats that changed hands for this load, or none.</param>
public sealed record MatchStartedFacts(string Version, string MapId, bool FullDetail, ImmutableArray<int> HandedOver);

/// <summary>The facts of a resolved strategic turn.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>strategic_resolution</c>: the full playback with its dice, every report and the missiles that were spent.</para>
/// <para>When to use: Written with the turn.</para>
/// <para>Expected outcome: Facts of every side, so the row is only for an observer of all sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The full playback.</param>
/// <param name="Reports">Every seat's report.</param>
/// <param name="SpentMissiles">The missiles that were used up.</param>
public sealed record StrategicResolutionFacts(TurnPlayback? Playback, ImmutableArray<TurnReport> Reports, ImmutableArray<UnitId> SpentMissiles);

/// <summary>What one seat was shown of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>seat_playback</c>.</para>
/// <para>When to use: Written with the turn, one for each seat.</para>
/// <para>Expected outcome: Only what that seat saw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The seat's playback.</param>
/// <param name="Report">The seat's report, or null for a seat with none.</param>
public sealed record SeatPlaybackFacts(TurnPlayback Playback, TurnReport? Report);

/// <summary>The facts of a battle's start.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>battle_started</c>.</para>
/// <para>When to use: Written with the write that starts a battle.</para>
/// <para>Expected outcome: The id, the hex and the parties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's id.</param>
/// <param name="Hex">The strategic hex.</param>
/// <param name="Parties">The parties.</param>
public sealed record BattleStartedFacts(BattleId Battle, HexCell Hex, BattleParties Parties);

/// <summary>The facts of a handover while the match waited.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>seat_handed_over</c>.</para>
/// <para>When to use: Written with the handover.</para>
/// <para>Expected outcome: The seat's number, and the battle's new parties when it was in one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat's number.</param>
/// <param name="Battle">The open battle's id, or null.</param>
/// <param name="Parties">The battle's parties after the handover, or null.</param>
public sealed record SeatHandedOverFacts(int Seat, BattleId? Battle, BattleParties? Parties);

/// <summary>The facts of a match that its victory rule ended.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>match_ended</c>.</para>
/// <para>When to use: Written with the last frame.</para>
/// <para>Expected outcome: The result and each seat's place and tally.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Result">The result.</param>
/// <param name="Seats">Each seat's place and tally.</param>
public sealed record MatchEndedFacts(MatchResult Result, ImmutableArray<EndedSeat> Seats);

/// <summary>A seat's place and tally at the end of a match.</summary>
/// <remarks>
/// <para>Purpose: Part of <see cref="MatchEndedFacts"/>.</para>
/// <para>When to use: In the payload of <c>match_ended</c>.</para>
/// <para>Expected outcome: No nickname.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Place">Its place, or null.</param>
/// <param name="Tally">What its commander used.</param>
public sealed record EndedSeat(SeatId Seat, int? Place, CommanderTally Tally);
