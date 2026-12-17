using System.Collections.Immutable;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>Everything the charts dialog draws, at one moment.</summary>
/// <remarks>
/// <para>Purpose: The port's answer to the reference's MatchChartsSnapshot. Every chart reads this one value, so they cannot disagree.</para>
/// <para>When to use: Built by <see cref="ChartsSnapshotBuilder"/> each time the dialog opens or redraws.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seats">Every side of the match in side order, a hidden human's included.</param>
/// <param name="Turns">The recorded turns in turn order.</param>
/// <param name="CurrentTurn">The match's current turn.</param>
/// <param name="Agreements">Each agreement with its versions, verdicts and attacks.</param>
public sealed record ChartsSnapshot(ImmutableArray<ChartSeat> Seats, ImmutableArray<ChartTurn> Turns, int CurrentTurn, ImmutableArray<AgreementHistoryEntry> Agreements)
{
    /// <summary>Tells whether no turn is recorded.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog then shows its one sentence.</para>
    /// <para>When to use: When the dialog draws.</para>
    /// <para>Expected outcome: True when <see cref="Turns"/> is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Turns.IsDefaultOrEmpty;
}
