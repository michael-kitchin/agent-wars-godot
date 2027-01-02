using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.Timelines;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Replay;

/// <summary>Holds what <see cref="ReplayFrameBuilder"/> needs to make a frame.</summary>
/// <remarks>
/// <para>Purpose: The recording and the host's replay both turn the facts of a step into a frame. One input record keeps the call short.</para>
/// <para>When to use: Made by a frame source for each step it reads.</para>
/// <para>Expected outcome: A plain record with required properties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplayFrameInput
{
    /// <summary>Gets the map.</summary>
    public required GameMap Map { get; init; }

    /// <summary>Gets the turn or battle beat that the frame shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the step on the timeline.</para>
    /// <para>When to use: By the caller of the builder.</para>
    /// <para>Expected outcome: A step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimelineStep Step { get; init; }

    /// <summary>Gets a value saying whether Play runs the turn before as it arrives here.</summary>
    /// <remarks>
    /// <para>Purpose: Passed on to the frame.</para>
    /// <para>When to use: For a replay of a match.</para>
    /// <para>Expected outcome: False when left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaysTurn { get; init; }

    /// <summary>Gets the battle facts of a beat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Passed on to the frame.</para>
    /// <para>When to use: For a beat.</para>
    /// <para>Expected outcome: Null for a turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFrame? Battle { get; init; }

    /// <summary>Gets the last beat of the battle that ended just before, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Passed on to the frame.</para>
    /// <para>When to use: After an ended battle.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndFrame? BattleEnd { get; init; }

    /// <summary>Gets the last beat of this step's own battle, when this step is that beat and the battle has ended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that ended in the open turn, or that ended the match, has no later step that could show its last beat.</para>
    /// <para>When to use: By playback, and only on the last step of the timeline, because any other step leaves it to <see cref="BattleEnd"/> of the next.</para>
    /// <para>Expected outcome: Null for a turn, for any earlier beat and for a battle that was left or is still open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndFrame? OwnBattleEnd { get; init; }

    /// <summary>Gets the world map at the step.</summary>
    public required MatchView View { get; init; }

    /// <summary>Gets the view before the turn that led to it, or null for the first turn.</summary>
    public MatchView? ViewBefore { get; init; }

    /// <summary>Gets the playback that led to the view, or null.</summary>
    public TurnPlayback? Playback { get; init; }

    /// <summary>Gets every seat's report of the turn, empty except for a step of every side of the running match.</summary>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];

    /// <summary>Gets where and when the shown units were formed.</summary>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];

    /// <summary>Gets the sight beams of the turn.</summary>
    public ImmutableArray<SightBeam> Sights { get; init; } = [];

    /// <summary>Gets the hexes that were lost to a side, which the playback shows.</summary>
    public ImmutableArray<HexCell> LostHexes { get; init; } = [];

    /// <summary>Gets the units that were hired as mercenaries.</summary>
    public ImmutableHashSet<UnitId> Mercenaries { get; init; } = [];

    /// <summary>Gets the seat that watches, or null for an observer.</summary>
    public SeatId? Viewer { get; init; }

    /// <summary>Gets whether the viewer sees every side.</summary>
    public bool Observing { get; init; }
}
