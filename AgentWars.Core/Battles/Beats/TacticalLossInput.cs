using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The records of one battle beat that its loss note reads.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalLossAttributionInput</c>, which keeps the builders under the argument limit.</para>
/// <para>When to use: By <see cref="TacticalLosses"/>, once for each beat.</para>
/// <para>Expected outcome: Every list is complete for the beat, and an empty one is fine.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record TacticalLossInput
{
    /// <summary>The kills that direct fire scored in the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the victims of direct fire in the ranged loss group of the note.</para>
    /// <para>When to use: Filled from the playback's direct-fire kills, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One kill edge for each victim, in the order the fire resolved; empty when no direct fire killed anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> DirectFire { get; init; }

    /// <summary>The kills that return fire scored in the beat, anti-air shots included.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the victims of return fire and anti-air shots in the return-fire loss group of the note.</para>
    /// <para>When to use: Filled from the playback's return-fire kills, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One kill edge for each victim; empty when no return fire killed anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> ReturnFire { get; init; }

    /// <summary>The kills that melee scored in the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the victims of melee in the melee loss group of the note.</para>
    /// <para>When to use: Filled from the playback's melee kills, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One kill edge for each victim; empty when no melee killed anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> Melee { get; init; }

    /// <summary>The kills that air strikes scored in the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the victims of air strikes in the air-strike loss group, and lets the summary tell which strikers were lost.</para>
    /// <para>When to use: Filled from the playback's air-strike kills, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One kill edge for each victim; empty when no strike killed anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> AirStrike { get; init; }

    /// <summary>Every sub-unit that the beat removed, ranged and melee casualties together.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the owner and type of each lost sub-unit, which the summary counts by owner and loss group.</para>
    /// <para>When to use: Merged from the playback's ranged and melee removals by <see cref="BeatLossNote"/>, one entry for each id with the last state kept; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: Each lost sub-unit once; empty when the beat lost nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> Removed { get; init; }

    /// <summary>The sub-units as they stood after movement and before the ferries landed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which lost sub-units were aboard a carrier that was lost too, and gives the facts of units that later moved away.</para>
    /// <para>When to use: Set to the beat's state after movement, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: Every sub-unit of the battle at that point, carriers and their cargo included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> BeforeFerry { get; init; }

    /// <summary>The sub-units still standing after the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the owner and type facts of units that survived, which the summary needs to name the side of a kill.</para>
    /// <para>When to use: Set to the battle's sub-units once the beat has resolved, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: Every surviving sub-unit; empty when both sides were wiped out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> After { get; init; }

    /// <summary>One row for each air strike flown in the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which strikers did not return to base, so that a striker lost on its mission counts as a loss of its owner.</para>
    /// <para>When to use: Filled from the playback's strike moves, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One row for each striker, with whether it returns to base; empty when no strike was flown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AirStrikeMove> StrikeMoves { get; init; }

    /// <summary>One row for each air drop flown in the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which drop aircraft did not return to base, so that their loss counts for their owner.</para>
    /// <para>When to use: Filled from the playback's drop moves, built by <see cref="BeatLossNote"/> from the beat's playback and by the beat report in Presentation; read by <see cref="TacticalLosses.Summarize"/>.</para>
    /// <para>Expected outcome: One row for each drop aircraft, with whether it returns to base; empty when no drop was flown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AirDropMove> DropMoves { get; init; }
}
