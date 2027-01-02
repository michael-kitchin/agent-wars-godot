using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Style;

namespace AgentWars.Godot.Play;

/// <summary>Shows the update toast and the message window for the steps of a replay of the running match.</summary>
/// <remarks>
/// <para>Purpose: The reference shows both on each step of its replay and files nothing. The port does the same for a match played here and keeps recordings of the Electron game to facts only.</para>
/// <para>When to use: The live replay and the beat replay call it after each step lands, except the first, and close it when they end.</para>
/// <para>Expected outcome: The toast shows the step's summary and the window the lines that this seat already received for that turn or beat. No entry is filed and no line is marked read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map of the match.</param>
/// <param name="reports">Reads the Reports log, or null before it exists.</param>
/// <param name="messages">Reads the message window, or null before it exists.</param>
internal sealed class ReplayDialogs(GameMap map, Func<MatchReports?> reports, Func<MatchMessages?> messages)
{
    /// <summary>Shows the toast and the words of a turn step.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the old toast and window, then shows the step's own.</para>
    /// <para>When to use: When a turn step lands, after the first recorded step.</para>
    /// <para>Expected outcome: The toast and the window follow the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The step.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void Turn(ReplayFrame frame, SeatId? viewer)
    {
        if (reports() is { } log)
        {
            // Noted first, so a unit lost before this client loaded the match still shows its flag.
            log.NoteBirths(frame.Births);
            log.ShowStep(map, frame.View, frame.Reports, viewer);
        }

        if (messages() is { } window)
        {
            window.ShowPast(ReplayDispatches.ForTurn(window.Dispatches(), frame.TurnNumber));
        }
    }

    /// <summary>Shows the toast and the words of a beat step.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows its losses and the lines written at it.</para>
    /// <para>When to use: When a beat step lands, after the first.</para>
    /// <para>Expected outcome: The toast and the window follow the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The beat.</param>
    /// <param name="strategic">The newest world view, for the names of the sides, or null.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void Beat(BeatFrame frame, MatchView? strategic, SeatId? viewer)
    {
        ReportText? text = null;
        if (strategic is not null && frame.Before is { } before && frame.Playback is { } playback)
        {
            ImmutableArray<SeatId> order = [.. strategic.Seats.Select(seat => seat.Id)];
            text = BeatReport.Build(new BeatReportInput(before, frame.View, playback, viewer, order, owner => SideNames.Of(map, strategic, owner)));
        }

        reports()?.ShowOnly(map, text);
        if (messages() is { } window)
        {
            window.ShowPast(ReplayDispatches.ForBeat(window.Dispatches(), frame.View.Id, frame.Beat - 1));
        }
    }

    /// <summary>Shows the toast and the words of a beat of the timeline.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows its losses and the lines written at it, with the names of its own step and not of the live match.</para>
    /// <para>When to use: When a beat step of playback lands.</para>
    /// <para>Expected outcome: The toast and the window follow the beat. The first beat of a battle shows neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The step.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void Step(ReplayFrame frame, SeatId? viewer)
    {
        if (frame.Battle is not { Before: { } before, Playback: { } playback } beat)
        {
            Close();
            return;
        }

        MatchView strategic = frame.View;
        ImmutableArray<SeatId> order = [.. strategic.Seats.Select(seat => seat.Id)];
        reports()?.ShowOnly(map, BeatReport.Build(new BeatReportInput(before, beat.View, playback, viewer, order, owner => SideNames.Of(map, strategic, owner))));
        if (messages() is { } window)
        {
            window.ShowPast(ReplayDispatches.ForBeat(window.Dispatches(), beat.View.Id, beat.View.Beat - 1));
        }
    }

    /// <summary>Closes the toast and the window.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the replay closes both.</para>
    /// <para>When to use: When a replay ends.</para>
    /// <para>Expected outcome: Both are shut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        reports()?.ShowOnly(map, null);
        messages()?.ShowPast([]);
    }
}
