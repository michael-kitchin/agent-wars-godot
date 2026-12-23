using System.Collections.Immutable;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Godot.Net;

/// <summary>Copies the host's commander status into the Presentation records of the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Presentation cannot see the host's types, so this adapter copies fields and decides nothing. A joined player's cards are drawn from these reports.</para>
/// <para>When to use: When a <c>commanderStatus</c> update arrives, and for the status of a match in this process.</para>
/// <para>Expected outcome: One report for each row, field for field, with the planning time turned into the moment it began.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CommanderStatusAdapter
{
    /// <summary>Copies the rows of one status message.</summary>
    /// <remarks>
    /// <para>Purpose: The reports that the Commanders tab takes.</para>
    /// <para>When to use: On the main thread, when the message is read.</para>
    /// <para>Expected outcome: A report for each row, in the host's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The host's rows.</param>
    /// <param name="now">The time on this computer when the message was read.</param>
    public static ImmutableArray<CommanderReport> Reports(ImmutableArray<CommanderStatusRow> rows, DateTimeOffset now) =>
        rows.IsDefaultOrEmpty ? [] : [.. rows.Select(row => Report(row, now))];

    /// <summary>Names the phase that a host state stands for.</summary>
    /// <remarks>
    /// <para>Purpose: The same words for the status of this process and of a host on another computer.</para>
    /// <para>When to use: When a report is made.</para>
    /// <para>Expected outcome: The matching phase. An unknown state reads as built-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The host's state.</param>
    public static CommanderPhase PhaseOf(CommanderState state) => state switch
    {
        CommanderState.Planning => CommanderPhase.Planning,
        CommanderState.Ready => CommanderPhase.Ready,
        CommanderState.TimedOut => CommanderPhase.TimedOut,
        CommanderState.Out => CommanderPhase.Out,
        CommanderState.StandingOrders => CommanderPhase.StandingOrders,
        _ => CommanderPhase.BuiltIn,
    };

    /// <summary>Copies one row.</summary>
    /// <remarks>
    /// <para>Purpose: The planning time is a length on the wire, because the two clocks differ, and a moment on screen.</para>
    /// <para>When to use: By <see cref="Reports"/>.</para>
    /// <para>Expected outcome: The report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="now">The time of reading.</param>
    private static CommanderReport Report(CommanderStatusRow row, DateTimeOffset now) => new(row.Seat, PhaseOf(row.State))
    {
        Model = row.Model,
        PlanningSince = row.PlanningMilliseconds is { } planning ? now - TimeSpan.FromMilliseconds(planning) : null,
        TimedOutTurn = row.TimedOutTurn,
        Waited = row.WaitedMilliseconds is { } waited ? TimeSpan.FromMilliseconds(waited) : null,
        CostUsd = row.CostUsd,
        Consultations = row.Consultations,
        ThinkTime = TimeSpan.FromMilliseconds(row.ThinkMilliseconds),
        NoModel = row.NoModel == true,
        NoUnitsInBattle = row.NoUnitsInBattle == true,
    };
}
