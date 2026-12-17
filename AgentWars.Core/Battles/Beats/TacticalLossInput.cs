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
/// <param name="DirectFire">The direct-fire kills.</param>
/// <param name="ReturnFire">The return-fire kills, anti-air shots included.</param>
/// <param name="Melee">The melee kills.</param>
/// <param name="AirStrike">The air-strike kills.</param>
/// <param name="Removed">Every sub-unit the beat lost, melee casualties included.</param>
/// <param name="BeforeFerry">The sub-units after movement and before the ferries.</param>
/// <param name="After">The sub-units still standing after the beat.</param>
/// <param name="StrikeMoves">One row for each air strike.</param>
/// <param name="DropMoves">One row for each air drop.</param>
public sealed record TacticalLossInput(
    ImmutableArray<BattleKill> DirectFire,
    ImmutableArray<BattleKill> ReturnFire,
    ImmutableArray<BattleKill> Melee,
    ImmutableArray<BattleKill> AirStrike,
    ImmutableArray<SubUnit> Removed,
    ImmutableArray<SubUnit> BeforeFerry,
    ImmutableArray<SubUnit> After,
    ImmutableArray<AirStrikeMove> StrikeMoves,
    ImmutableArray<AirDropMove> DropMoves);
