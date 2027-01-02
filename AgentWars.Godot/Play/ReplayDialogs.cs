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
/// <para>When to use: Playback calls it as each step shows, the first included, and closes it when it ends.</para>
/// <para>Expected outcome: The toast shows the step's summary and the window the lines that this seat already received for that turn or beat, and the update of a battle that ended before the step. No entry is filed and no line is marked read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map of the match.</param>
/// <param name="reports">Reads the Reports log, or null before it exists.</param>
/// <param name="messages">Reads the message window, or null before it exists.</param>
internal sealed class ReplayDialogs(GameMap map, Func<MatchReports?> reports, Func<MatchMessages?> messages)
{
    /// <summary>Shows the toast and the words of a turn step.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the old toast and window, then shows the step's own, after the update of a battle that ended before the step.</para>
    /// <para>When to use: When a turn step lands.</para>
    /// <para>Expected outcome: The toast and the window follow the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The step.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    /// <returns>Whether an update or messages were put up.</returns>
    public bool Turn(ReplayFrame frame, SeatId? viewer)
    {
        bool shown = false;
        if (reports() is { } log)
        {
            // Noted first, so a unit lost before this client loaded the match still shows its flag.
            log.NoteBirths(frame.Births);
            ReportText? update = ReplayEnding.Joined(Ending(frame, frame.BattleEnd, viewer), MatchReports.StepText(map, frame.View, frame.Reports, viewer));
            log.ShowOnly(map, update);
            shown = update is not null;
        }

        if (messages() is { } window)
        {
            ImmutableArray<CommanderDispatch> words = ReplayDispatches.ForTurn(window.Dispatches(), frame.TurnNumber);
            window.ShowPast(words);
            shown |= !words.IsEmpty;
        }

        return shown;
    }

    /// <summary>Shows the toast and the words of a beat of the timeline.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows the losses that led to it and the lines written at it, with the names of its own step and not of the live match.</para>
    /// <para>When to use: When a beat step of playback lands.</para>
    /// <para>Expected outcome: The toast and the window follow the beat. The first beat of a battle has no losses of its own, and still shows its lines and an earlier battle's end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The step.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    /// <returns>Whether an update or messages were put up.</returns>
    public bool Step(ReplayFrame frame, SeatId? viewer)
    {
        if (frame.Battle is not { } beat)
        {
            Close();
            return false;
        }

        ReportText? update = Update(frame, beat, viewer);
        reports()?.ShowOnly(map, update);
        bool shown = update is not null;
        if (messages() is { } window)
        {
            ImmutableArray<CommanderDispatch> words = ReplayDispatches.ForBeat(window.Dispatches(), beat.View.Id, beat.View.Beat);
            window.ShowPast(words);
            shown |= !words.IsEmpty;
        }

        return shown;
    }

    /// <summary>Shows a beat's update again, followed by how its own battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: On the last step of the timeline, no later step can name the result.</para>
    /// <para>When to use: After <see cref="Step"/>, when the picture of the last step is up and its last beat has played or is not to play.</para>
    /// <para>Expected outcome: The toast holds the beat's own update and then the battle's end. The message window stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The step.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    public void StepWithOwnEnd(ReplayFrame frame, SeatId? viewer)
    {
        if (frame.Battle is { } beat)
        {
            reports()?.ShowOnly(map, ReplayEnding.Joined(Update(frame, beat, viewer), Ending(frame, frame.OwnBattleEnd, viewer)));
        }
    }

    /// <summary>The update of a beat step: a battle that ended before it, then the losses that led to it.</summary>
    private ReportText? Update(ReplayFrame frame, BattleFrame beat, SeatId? viewer)
    {
        MatchView strategic = frame.View;
        ImmutableArray<SeatId> order = [.. strategic.Seats.Select(seat => seat.Id)];
        ReportText? own = beat is { Before: { } before, Playback: { } playback }
            ? BeatReport.Build(new BeatReportInput(before, beat.View, playback, viewer, order, owner => SideNames.Of(map, strategic, owner)))
            : null;
        return ReplayEnding.Joined(Ending(frame, frame.BattleEnd, viewer), own);
    }

    /// <summary>The update of a battle that ended.</summary>
    private ReportText? Ending(ReplayFrame frame, BattleEndFrame? end, SeatId? viewer) =>
        ReplayEnding.Of(end, [.. frame.View.Seats.Select(seat => seat.Id)], frame.Board.IsObserving ? null : viewer, owner => SideNames.Of(map, frame.View, owner));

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
