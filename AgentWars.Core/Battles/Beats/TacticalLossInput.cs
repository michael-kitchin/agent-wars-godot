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
    /// <summary>The direct-fire kills.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the direct-fire kills.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> DirectFire { get; init; }

    /// <summary>The return-fire kills, anti-air shots included.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the return-fire kills, anti-air shots included.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> ReturnFire { get; init; }

    /// <summary>The melee kills.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the melee kills.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> Melee { get; init; }

    /// <summary>The air-strike kills.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the air-strike kills.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<BattleKill> AirStrike { get; init; }

    /// <summary>Every sub-unit the beat lost, melee casualties included.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies every sub-unit the beat lost, melee casualties included.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> Removed { get; init; }

    /// <summary>The sub-units after movement and before the ferries.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sub-units after movement and before the ferries.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> BeforeFerry { get; init; }

    /// <summary>The sub-units still standing after the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sub-units still standing after the beat.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SubUnit> After { get; init; }

    /// <summary>One row for each air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies one row for each air strike.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AirStrikeMove> StrikeMoves { get; init; }

    /// <summary>One row for each air drop.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies one row for each air drop.</para>
    /// <para>When to use: Set it when a <see cref="TacticalLossInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AirDropMove> DropMoves { get; init; }
}
