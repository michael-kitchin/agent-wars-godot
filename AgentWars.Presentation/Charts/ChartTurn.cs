using System.Collections.Immutable;
using AgentWars.Core.Relations;
using AgentWars.Core.Statistics;

namespace AgentWars.Presentation.Charts;

/// <summary>What the charts show of one recorded turn.</summary>
/// <remarks>
/// <para>Purpose: The port's counterpart of the reference's TurnStatistics. The stances and postures are those of turn − 1 in the relations history, which keeps the turn that ended, so the column of turn T shows what stood at the end of turn T − 1.</para>
/// <para>When to use: In <see cref="ChartsSnapshot.Turns"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn of the frame.</param>
/// <param name="Sides">The numbers of each side the client has, in seat order.</param>
/// <param name="Stances">The stances in force, one for each reporter and subject.</param>
/// <param name="Taken">The hexes that sides took from each other in this turn.</param>
/// <param name="TakenKnown">Whether the captures are known. They are unknown when no side's losses are, as on the opening turn.</param>
/// <param name="Postures">The postures of the AI sides, or null when the turn has no posture list ("not recorded"), which only a recording has.</param>
public sealed record ChartTurn(int TurnNumber, ImmutableArray<SideStatistics> Sides, ImmutableArray<StanceEntry> Stances, ImmutableArray<HexesTaken> Taken, bool TakenKnown, ImmutableArray<PostureEntry>? Postures);
