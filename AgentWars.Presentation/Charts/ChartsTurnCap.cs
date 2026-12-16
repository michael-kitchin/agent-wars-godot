using System.Collections.Immutable;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Charts;

/// <summary>Cuts a snapshot after a turn.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's capChartsSnapshot. While a recording replays, the charts show only what had happened by the replay's turn.</para>
/// <para>When to use: Each time the replay's turn changes.</para>
/// <para>Expected outcome: The turns, agreement versions, verdicts and attacks after the turn are gone, an agreement with no version left is gone, a side that left later is back in the match, and the current turn is no later than the turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartsTurnCap
{
    /// <summary>Cuts a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the match as it stood at a turn.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: A new snapshot.</para>
    /// <para>Exceptions: An argument null exception when the snapshot is missing.</para>
    /// </remarks>
    /// <param name="snapshot">The whole snapshot.</param>
    /// <param name="turn">The last turn to keep.</param>
    /// <returns>The cut snapshot.</returns>
    public static ChartsSnapshot Cap(ChartsSnapshot snapshot, int turn)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ImmutableArray<AgreementHistoryEntry> agreements =
        [
            .. snapshot.Agreements
                .Select(entry => entry with
                {
                    Versions = [.. entry.Versions.Where(version => version.TurnNumber <= turn)],
                    Verdicts = [.. entry.Verdicts.Where(verdict => verdict.TurnNumber <= turn)],
                    Attacks = [.. entry.Attacks.Where(attack => attack.TurnNumber <= turn)],
                })
                .Where(entry => entry.Versions.Length > 0),
        ];
        return new ChartsSnapshot(
            [.. snapshot.Seats.Select(seat => seat.OutTurn is { } leftAt && leftAt > turn ? seat with { OutTurn = null } : seat)],
            [.. snapshot.Turns.Where(entry => entry.TurnNumber <= turn)],
            Math.Min(snapshot.CurrentTurn, turn),
            agreements);
    }
}
